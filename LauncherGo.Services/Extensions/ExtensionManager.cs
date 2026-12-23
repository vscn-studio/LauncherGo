using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using LauncherGo.Abstractions.Services;
using LauncherGo.PluginSdk;
using LauncherGo.Services.Paths;
using Microsoft.Extensions.DependencyInjection;

namespace LauncherGo.Services.Extensions;

public sealed partial class ExtensionManager(IServiceProvider services) : IExtensionManager
{
    public const string ManifestFileName = "manifest.json";
    private const string LegacyManifestFileName = "launchergo-extension.json";
    private const string PublishDirectoryName = ".launchergo-publish";
    private const string PackageDirectoryPrefix = ".package-";
    private const string WorkspaceMarker = ".workspace-layout";
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };
    private static readonly Regex IdPattern = new("^[a-z0-9][a-z0-9.-]{1,63}$", RegexOptions.CultureInvariant);
    private static readonly StringComparer PathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly ConcurrentDictionary<string, Runtime> _running = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _errors = new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<ExtensionLogEntry> _logs = new();
    private readonly ConcurrentDictionary<string, bool> _enabled = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _sources = new(StringComparer.OrdinalIgnoreCase);
    private string? _root;

    internal string LegacyRoot { get; init; } = Path.Combine(LauncherPathHelper.AppRoot, "extensions");
    public string InstallDirectory => _root ?? Path.Combine(WorkspacePathHelper.WorkspaceRoot, "extensions");
    private string Root => InstallDirectory;
    private string StatePath => Path.Combine(Root, "state.json");

    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        OpenWorkspaceAsync(WorkspacePathHelper.WorkspaceRoot, cancellationToken);

    public Task ResumeAfterRestartAsync(IReadOnlyDictionary<string, string[]> connections, CancellationToken cancellationToken = default) =>
        OpenWorkspaceAsync(WorkspacePathHelper.WorkspaceRoot, cancellationToken, connections);

    internal async Task OpenWorkspaceAsync(string workspaceRoot, CancellationToken cancellationToken = default,
        IReadOnlyDictionary<string, string[]>? connections = null)
    {
        string root = Path.Combine(LauncherPathHelper.GetWorkspaceRootOrDefault(workspaceRoot), "extensions");
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (PathComparer.Equals(root, _root)) return;
            bool migrated = MigrateLegacyRoot(root, cancellationToken);
            Directory.CreateDirectory(root);
            if (PathComparer.Equals(root, LegacyRoot)) MarkWorkspaceLayout(root);
            await StopAllLockedAsync(cancellationToken).ConfigureAwait(false);
            _root = root;
            _errors.Clear();
            lock (_logs) _logs.Clear();
            if (migrated) Log("host", "Information", $"已将旧扩展复制到 {Root}。");
            RestoreInterruptedUpdates();
            CleanupPendingDeletes();
            LoadState();
            PruneMissingExtensions();
            if (_enabled.GetValueOrDefault("serverbridge"))
            {
                _enabled["serverbridge"] = false;
                SaveState();
            }
            foreach (var id in _enabled.Where(pair => pair.Value).Select(pair => pair.Key).ToArray())
            {
                try { await StartWithConnectionsAsync(id, connections, cancellationToken).ConfigureAwait(false); }
                catch (Exception ex) { Log(id, "Error", ex.Message); }
            }
        }
        finally { _gate.Release(); }
    }

    public async Task ShutdownAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await StopAllLockedAsync(cancellationToken).ConfigureAwait(false);
            _root = null;
        }
        finally { _gate.Release(); }
    }

    // Older QQ packages and PluginSdk 3.0 can use the same host. Only expose the handoff
    // while invoking the corresponding extension under the manager's lifecycle lock.
    private async Task StartWithConnectionsAsync(string id, IReadOnlyDictionary<string, string[]>? connections, CancellationToken token)
    {
        if (id != "qqbot" || connections == null)
        {
            await StartLockedAsync(id, token).ConfigureAwait(false);
            return;
        }
        AppContext.SetData("LauncherGo.ResumingServices", connections);
        try { await StartLockedAsync(id, token).ConfigureAwait(false); }
        finally { AppContext.SetData("LauncherGo.ResumingServices", null); }
    }

    private async Task StopForRestartAsync(string id, Dictionary<string, string[]> connections, CancellationToken token)
    {
        if (id != "qqbot") { await StopLockedAsync(id, token).ConfigureAwait(false); return; }
        AppContext.SetData("LauncherGo.RestartingServices", connections);
        try { await StopLockedAsync(id, token).ConfigureAwait(false); }
        finally { AppContext.SetData("LauncherGo.RestartingServices", null); }
    }

    public async Task PrepareForRestartAsync(Func<Dictionary<string, string[]>, Task> saveState, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var connections = new Dictionary<string, string[]>();
            bool hadBot = _running.ContainsKey("qqbot");
            try
            {
                if (hadBot)
                {
                    await StopForRestartAsync("qqbot", connections, cancellationToken).ConfigureAwait(false);
                }
                await saveState(connections).ConfigureAwait(false);
            }
            catch
            {
                if (hadBot) await StartWithConnectionsAsync("qqbot", connections, CancellationToken.None).ConfigureAwait(false);
                throw;
            }
            await StopAllLockedAsync(cancellationToken, preserveBackgroundHosts: true).ConfigureAwait(false);
            _root = null;
        }
        finally { _gate.Release(); }
    }

    private async Task StopAllLockedAsync(CancellationToken cancellationToken, bool preserveBackgroundHosts = false)
    {
        foreach (string id in _running.Keys)
        {
            // These official extensions already run detached hosts. Their ordinary StopAsync
            // explicitly terminates those hosts, including in packages installed before 3.0.1.
            if (preserveBackgroundHosts && id is ("servermap" or "gateway"))
            {
                if (_running.TryRemove(id, out var detached)) detached.LoadContext.Unload();
                continue;
            }
            try { await StopLockedAsync(id, cancellationToken).ConfigureAwait(false); }
            catch (Exception ex) { Log(id, "Error", ex.Message); }
        }
    }

    public IReadOnlyList<ExtensionDescriptor> GetInstalled()
    {
        string root = Root;
        if (!Directory.Exists(root)) return [];
        var descriptors = new List<ExtensionDescriptor>();
        foreach (var directory in Directory.EnumerateDirectories(root))
        {
            var id = Path.GetFileName(directory);
            if (!IsExtensionId(id)) continue;
            string? manifestPath = FindManifestPath(directory);
            if (manifestPath is null) continue;
            try
            {
                var manifest = ReadManifest(manifestPath);
                bool enabled = _enabled.GetValueOrDefault(manifest.Id);
                descriptors.Add(new(manifest.Id, manifest.Name, manifest.Version, manifest.Description, manifest.Author,
                    _sources.GetValueOrDefault(manifest.Id, ""), enabled, _running.ContainsKey(manifest.Id), _errors.GetValueOrDefault(manifest.Id))
                    { Icon = InstalledIcon(manifestPath, manifest.Icon) });
            }
            catch (Exception ex)
            {
                descriptors.Add(new(id, id, "", "", "", _sources.GetValueOrDefault(id, ""),
                    _enabled.GetValueOrDefault(id), false, ex.Message));
            }
        }
        return descriptors.OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    public IReadOnlyList<ExtensionPageLink> GetPages() => _running.Values
        .SelectMany(runtime => runtime.Pages.Select(page => new ExtensionPageLink(runtime.Id, runtime.Name,
            page.ChineseTitle is { Length: > 0 } chinese
                ? page with { Title = ExtensionLayout.L(chinese, page.Title) } : page)))
        .OrderBy(page => page.ExtensionName, StringComparer.CurrentCultureIgnoreCase)
        .ThenBy(page => page.Page.Title, StringComparer.CurrentCultureIgnoreCase)
        .ToArray();

    public Avalonia.Controls.Control CreatePage(string extensionId, string pageId, ILauncherGoExtensionUi ui)
    {
        if (!_running.TryGetValue(extensionId, out var runtime))
            throw new InvalidOperationException(ServiceMessages.Format("ExtensionManagerExtensionIsNotRunning", extensionId));
        if (!runtime.Pages.Any(page => page.Id == pageId))
            throw new InvalidOperationException(ServiceMessages.Format("ExtensionManagerExtensionPageNotFound", extensionId, pageId));
        return runtime.Extension.CreatePage(pageId, runtime.Api, ui);
    }

    public IReadOnlyList<ExtensionLogEntry> GetLogs()
    {
        lock (_logs) return _logs.ToArray();
    }

    public Task InstallFromGitAsync(string repository, string? branch = null, CancellationToken cancellationToken = default) =>
        InstallGitPackageAsync(repository, branch, "", null, cancellationToken);

    public Task InstallFromCatalogAsync(ExtensionCatalogEntry entry, CancellationToken cancellationToken = default) =>
        InstallGitPackageAsync(entry.Repository, entry.Branch, entry.Directory, entry, cancellationToken);

    private async Task InstallGitPackageAsync(string repository, string? branch, string directory, ExtensionCatalogEntry? catalog, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(repository)) throw new ArgumentException(ServiceMessages.Get("ExtensionManagerEnterAGitRepositoryURL"), nameof(repository));
        if (directory.Length > 0 && !IsPackageRelativePath(directory)) throw new InvalidDataException(ServiceMessages.Get("ExtensionManagerInvalidExtensionRepositorySubdirectory"));
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        string? staging = null;
        string? checkout = null;
        try
        {
            string packageDirectory = CreateStagedPackage(out staging);
            var arguments = new List<string> { "clone", "--no-local", "--depth", "1" };
            if (OperatingSystem.IsWindows()) arguments.AddRange(["--config", "core.longpaths=true"]);
            if (directory.Length > 0)
            {
                checkout = Path.Combine(Root, ".checkout-" + Guid.NewGuid().ToString("N"));
                arguments.Add("--no-checkout");
            }
            if (!string.IsNullOrWhiteSpace(branch))
            {
                arguments.Add("--branch");
                arguments.Add(branch.Trim());
            }
            arguments.Add("--");
            arguments.Add(repository.Trim());
            arguments.Add(checkout ?? packageDirectory);
            Uri.TryCreate(repository, UriKind.Absolute, out var remote);
            await RunProcessAsync("git", arguments, Root, cancellationToken, catalog == null ? null : remote).ConfigureAwait(false);
            if (checkout != null)
            {
                await RunProcessAsync("git", ["--literal-pathspecs", "restore", "--source=HEAD", "--worktree", "--", directory], checkout, cancellationToken).ConfigureAwait(false);
                var package = ResolveInside(checkout, directory);
                CopyDirectory(package, packageDirectory, cancellationToken, skipBuildOutputs: !string.IsNullOrWhiteSpace(ReadManifest(PackageManifestPath(package)).ProjectFile));
            }
            string source = catalog == null ? repository.Trim() : $"{repository} @ {branch}" + (directory.Length == 0 ? "" : $" · {directory}");
            await InstallStagedAsync(staging, packageDirectory, source, cancellationToken, catalog).ConfigureAwait(false);
            staging = null;
        }
        finally
        {
            if (staging is not null) TryDeleteDirectory(staging);
            if (checkout is not null) TryDeleteDirectory(checkout);
            _gate.Release();
        }
    }

    public async Task InstallFromDirectoryAsync(string directory, CancellationToken cancellationToken = default)
    {
        string source = Path.GetFullPath(directory);
        if (!Directory.Exists(source)) throw new DirectoryNotFoundException(source);
        var manifest = ReadManifest(PackageManifestPath(source));
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        string? staging = null;
        try
        {
            string packageDirectory = CreateStagedPackage(out staging);
            bool buildFromSource = !string.IsNullOrWhiteSpace(manifest.ProjectFile);
            CopyDirectory(source, packageDirectory, cancellationToken, skipBuildOutputs: buildFromSource);
            await InstallStagedAsync(staging, packageDirectory, source, cancellationToken).ConfigureAwait(false);
            staging = null;
        }
        finally
        {
            if (staging is not null) TryDeleteDirectory(staging);
            _gate.Release();
        }
    }

    public async Task SetEnabledAsync(string extensionId, bool enabled, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            string id = NormalizeInstalledId(extensionId);
            if (enabled)
            {
                try { await StartLockedAsync(id, cancellationToken).ConfigureAwait(false); }
                catch
                {
                    _enabled[id] = false;
                    SaveState();
                    throw;
                }
                _enabled[id] = true;
            }
            else
            {
                await StopLockedAsync(id, cancellationToken).ConfigureAwait(false);
                _enabled[id] = false;
            }
            SaveState();
        }
        finally { _gate.Release(); }
    }

    public async Task RestartAsync(string extensionId, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            string id = NormalizeInstalledId(extensionId);
            if (!_enabled.GetValueOrDefault(id)) throw new InvalidOperationException(ServiceMessages.Get("ExtensionManagerEnableTheExtensionFirst"));
            await StopLockedAsync(id, cancellationToken).ConfigureAwait(false);
            await StartLockedAsync(id, cancellationToken).ConfigureAwait(false);
        }
        finally { _gate.Release(); }
    }

    public async Task RemoveAsync(string extensionId, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            string id = NormalizeInstalledId(extensionId);
            await StopLockedAsync(id, cancellationToken).ConfigureAwait(false);
            string path = PluginPath(id);
            if (Directory.Exists(path))
            {
                try
                {
                    await DeleteDirectoryWithRetryAsync(path, cancellationToken).ConfigureAwait(false);
                }
                catch (IOException)
                {
                    if (!TryMoveToPendingDelete(path, id)) throw;
                    Log(id, "Warning", "扩展文件仍被系统占用，已安排在下次启动时清理。 ");
                }
                catch (UnauthorizedAccessException)
                {
                    if (!TryMoveToPendingDelete(path, id)) throw;
                    Log(id, "Warning", "扩展文件仍被系统占用，已安排在下次启动时清理。 ");
                }
            }
            _enabled.TryRemove(id, out _);
            _sources.TryRemove(id, out _);
            _errors.TryRemove(id, out _);
            SaveState();
            Log(id, "Information", "扩展已卸载。");
        }
        finally { _gate.Release(); }
    }

    private string CreateStagedPackage(out string staging)
    {
        // A collectible context can keep assemblies at their old absolute paths alive after uninstall.
        // Move this whole tree into place so each installation keeps its own paths, including dependencies.
        string installationId = Guid.NewGuid().ToString("N");
        staging = Path.Combine(Root, ".staging-" + installationId);
        return Directory.CreateDirectory(Path.Combine(staging, PackageDirectoryPrefix + installationId)).FullName;
    }

    private async Task InstallStagedAsync(string staging, string packageDirectory, string source, CancellationToken cancellationToken, ExtensionCatalogEntry? catalog = null)
    {
        string manifestPath = PackageManifestPath(packageDirectory);
        var manifest = ReadManifest(manifestPath);
        EnsureInstallable(manifest.Id);
        if (catalog != null && catalog.Id != manifest.Id)
            throw new InvalidDataException(ServiceMessages.Format("ExtensionManagerTheCatalogExtensionIDDiffersFromThe", catalog.Id, manifest.Id));
        if (catalog != null && catalog.Version != manifest.Version)
            throw new InvalidDataException(ExtensionLayout.L("扩展版本已变更，请刷新扩展库。", "The extension version changed. Refresh the catalog."));
        string destination = PluginPath(manifest.Id);
        var installed = FindManifestPath(destination);
        bool update = catalog != null && installed != null && ReadManifest(installed).Version != manifest.Version;
        if (!update && (installed != null || _running.ContainsKey(manifest.Id)))
            throw new InvalidOperationException(ServiceMessages.Format("ExtensionManagerExtensionAlreadyInstalled", manifest.Id));
        string assemblyRoot = packageDirectory;
        if (!string.IsNullOrWhiteSpace(manifest.ProjectFile))
        {
            string project = ResolveInside(packageDirectory, manifest.ProjectFile);
            if (!File.Exists(project)) throw new FileNotFoundException(ServiceMessages.Get("ExtensionManagerExtensionProjectFileNotFound"), project);
            assemblyRoot = Path.Combine(packageDirectory, PublishDirectoryName);
            string feed = Path.Combine(Root, "packages");
            EnsureSdkPackages(feed);
            // Some SDK versions treat a second --source URL as a relative Windows path.
            string config = Path.Combine(staging, ".restore.config");
            try
            {
                new XDocument(new XElement("configuration", new XElement("packageSources",
                    new XElement("clear"),
                    new XElement("add", new XAttribute("key", "LauncherGo"), new XAttribute("value", feed)),
                    new XElement("add", new XAttribute("key", "nuget.org"), new XAttribute("value", "https://api.nuget.org/v3/index.json")))))
                    .Save(config);
                await RunProcessAsync("dotnet", ["restore", project, "-p:Configuration=Release", "--configfile", config],
                    packageDirectory, cancellationToken).ConfigureAwait(false);
            }
            finally { File.Delete(config); }
            await RunProcessAsync("dotnet", ["publish", project, "--no-restore", "--configuration", "Release", "--output", assemblyRoot],
                packageDirectory, cancellationToken).ConfigureAwait(false);
            File.Copy(manifestPath, Path.Combine(assemblyRoot, ManifestFileName), overwrite: true);
        }
        string assemblyPath = ResolveInside(assemblyRoot, manifest.EntryAssembly);
        if (!File.Exists(assemblyPath)) throw new FileNotFoundException(ServiceMessages.Get("ExtensionManagerExtensionEntryAssemblyNotFound"), assemblyPath);

        string gitDirectory = Path.Combine(packageDirectory, ".git");
        if (Directory.Exists(gitDirectory)) DeleteCopiedDirectory(gitDirectory);
        if (update)
        {
            await ReplaceInstalledAsync(manifest.Id, staging, destination, source, cancellationToken).ConfigureAwait(false);
            Log(manifest.Id, "Information", $"已更新 {manifest.Name} {manifest.Version}。");
            return;
        }
        if (Directory.Exists(destination))
        {
            if (!Directory.Exists(Path.Combine(destination, PublishDirectoryName)))
                throw new IOException(ServiceMessages.Format("ExtensionManagerTheInstallationDirectoryIsAlreadyInUse", destination));
            await DeleteDirectoryWithRetryAsync(destination, cancellationToken).ConfigureAwait(false);
        }
        Directory.Move(staging, destination);
        _enabled[manifest.Id] = false;
        _sources[manifest.Id] = source;
        SaveState();
        Log(manifest.Id, "Information", $"已安装 {manifest.Name} {manifest.Version}。");
    }

    private async Task ReplaceInstalledAsync(string id, string staging, string destination, string source, CancellationToken token)
    {
        var previous = Path.Combine(Root, ".previous-" + id);
        var retired = Path.Combine(Root, $".pending-delete-{id}-{Guid.NewGuid():N}");
        var oldSource = _sources.GetValueOrDefault(id);
        var wasRunning = _running.ContainsKey(id);
        var connections = new Dictionary<string, string[]>();
        token.ThrowIfCancellationRequested();
        await StopForRestartAsync(id, connections, token).ConfigureAwait(false);
        bool movedOld = false, movedNew = false;
        try
        {
            Directory.Move(destination, previous);
            movedOld = true;
            Directory.Move(staging, destination);
            movedNew = true;
            if (_enabled.GetValueOrDefault(id)) await StartWithConnectionsAsync(id, connections, token).ConfigureAwait(false);
            _sources[id] = source;
            SaveState();
            Directory.Move(previous, retired);
        }
        catch
        {
            if (movedNew)
            {
                await StopLockedAsync(id, CancellationToken.None).ConfigureAwait(false);
                Directory.Move(destination, retired);
            }
            if (movedOld) Directory.Move(previous, destination);
            if (oldSource != null) _sources[id] = oldSource;
            else _sources.TryRemove(id, out _);
            SaveState();
            if (wasRunning) await StartWithConnectionsAsync(id, connections, CancellationToken.None).ConfigureAwait(false);
            throw;
        }
        finally { TryDeleteDirectory(retired); }
    }

    private async Task StartLockedAsync(string id, CancellationToken cancellationToken)
    {
        EnsureInstallable(id);
        if (_running.ContainsKey(id)) return;
        string manifestPath = FindManifestPath(PluginPath(id), out string packageDirectory) ?? Path.Combine(packageDirectory, ManifestFileName);
        var manifest = ReadManifest(manifestPath);
        if (!string.Equals(manifest.Id, id, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(ServiceMessages.Get("ExtensionManagerTheExtensionDirectoryNameDoesNotMatch"));

        bool precompiled = string.IsNullOrWhiteSpace(manifest.ProjectFile);
        string assemblyRoot = precompiled ? packageDirectory : Path.Combine(packageDirectory, PublishDirectoryName);
        string assemblyPath = ResolveInside(assemblyRoot, manifest.EntryAssembly);
        if (precompiled && !File.Exists(assemblyPath))
            assemblyPath = ResolveInside(Path.GetDirectoryName(manifestPath)!, manifest.EntryAssembly);
        ExtensionLoadContext? loadContext = null;
        ILauncherGoExtension? extension = null;
        try
        {
            if (OperatingSystem.IsWindows())
                RetireLegacyPortableHostPolicy(AppContext.BaseDirectory, RuntimeEnvironment.GetRuntimeDirectory());
            loadContext = new ExtensionLoadContext(assemblyPath);
            var assembly = loadContext.LoadFromAssemblyPath(assemblyPath);
            Type? entryType = manifest.EntryType is { Length: > 0 } typeName
                ? assembly.GetType(typeName, throwOnError: false, ignoreCase: false)
                : assembly.GetTypes().SingleOrDefault(type => !type.IsAbstract && typeof(ILauncherGoExtension).IsAssignableFrom(type));
            if (entryType == null || !typeof(ILauncherGoExtension).IsAssignableFrom(entryType) || entryType.IsAbstract)
                throw new InvalidDataException(ServiceMessages.Get("ExtensionManagerTheExtensionEntryTypeMustImplementILauncherGoExtension"));
            extension = Activator.CreateInstance(entryType) as ILauncherGoExtension
                ?? throw new InvalidDataException(ServiceMessages.Get("ExtensionManagerTheExtensionEntryTypeNeedsAPublic"));
            var api = new ExtensionApi(services, manifest.Id, Path.Combine(Root, "data", manifest.Id), (message, level) => Log(manifest.Id, level, message));
            Directory.CreateDirectory(api.DataDirectory);
            await extension.StartAsync(api, cancellationToken).ConfigureAwait(false);
            var pages = extension.GetPages();
            if (pages.Any(page => string.IsNullOrWhiteSpace(page.Id) || string.IsNullOrWhiteSpace(page.Title)) ||
                pages.Select(page => page.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != pages.Count)
                throw new InvalidDataException(ServiceMessages.Get("ExtensionManagerUseUniqueExtensionPageIDsAndEnter"));
            _running[id] = new Runtime(id, manifest.Name, loadContext, extension, api, pages.ToArray());
            _errors.TryRemove(id, out _);
            Log(id, "Information", "扩展已启动。");
        }
        catch (Exception ex)
        {
            if (extension != null)
            {
                try { await extension.StopAsync(CancellationToken.None).ConfigureAwait(false); }
                catch (Exception stopError) { Log(id, "Error", stopError.Message); }
            }
            loadContext?.Unload();
            _errors[id] = ex.Message;
            Log(id, "Error", ex.Message);
            throw;
        }
    }

    private static void EnsureInstallable(string id)
    {
        if (id.Equals("serverbridge", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(ExtensionLayout.L("Server Bridge 已移至实例配置。", "Server Bridge is now in instance settings."));
    }

    private async Task StopLockedAsync(string id, CancellationToken cancellationToken)
    {
        if (!_running.TryRemove(id, out var runtime)) return;
        try
        {
            await runtime.Extension.StopAsync(cancellationToken).ConfigureAwait(false);
            Log(id, "Information", "扩展已停止。");
        }
        catch (Exception ex)
        {
            _errors[id] = ex.Message;
            Log(id, "Error", ex.Message);
            throw;
        }
        finally { runtime.LoadContext.Unload(); }
    }

    private string NormalizeInstalledId(string extensionId)
    {
        if (!IsExtensionId(extensionId)) throw new ArgumentException(ServiceMessages.Get("ExtensionManagerInvalidExtensionID"), nameof(extensionId));
        if (FindManifestPath(PluginPath(extensionId)) is null)
            throw new DirectoryNotFoundException(ServiceMessages.Format("ExtensionManagerExtensionIsNotInstalled", extensionId));
        return extensionId;
    }

    private static bool IsExtensionId(string id) =>
        id is not ("data" or "packages") && !id.EndsWith('.') && IdPattern.IsMatch(id);

    private static ExtensionManifest ReadManifest(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException(ServiceMessages.Format("ExtensionManagerMissingExtensionManifest", ManifestFileName), path);
        if (new FileInfo(path).Length > 64 * 1024) throw new InvalidDataException(ServiceMessages.Get("ExtensionManagerTheExtensionManifestExceedsKiB"));
        var manifest = JsonSerializer.Deserialize<ExtensionManifest>(File.ReadAllText(path), JsonOptions)
            ?? throw new InvalidDataException(ServiceMessages.Get("ExtensionManagerTheExtensionManifestIsEmpty"));
        if (manifest.ApiVersion != 1) throw new InvalidDataException(ServiceMessages.Format("ExtensionManagerUnsupportedExtensionAPIVersion", manifest.ApiVersion));
        if (string.IsNullOrEmpty(manifest.Id) || !IsExtensionId(manifest.Id) || string.IsNullOrWhiteSpace(manifest.Name) || string.IsNullOrWhiteSpace(manifest.Version) ||
            string.IsNullOrWhiteSpace(manifest.EntryAssembly))
            throw new InvalidDataException(ServiceMessages.Get("ExtensionManagerTheExtensionManifestNeedsValidIdName"));
        return manifest;
    }

    private static string PackageManifestPath(string directory)
    {
        string manifest = Path.Combine(directory, ManifestFileName);
        if (File.Exists(manifest)) return manifest;
        string legacy = Path.Combine(directory, LegacyManifestFileName);
        return File.Exists(legacy) ? legacy : manifest;
    }

    private static string? FindManifestPath(string directory) => FindManifestPath(directory, out _);

    private static string? FindManifestPath(string directory, out string packageDirectory)
    {
        packageDirectory = directory;
        if (!Directory.Exists(directory)) return null;
        string rootManifest = PackageManifestPath(directory);
        if (File.Exists(rootManifest)) return rootManifest;
        string publishedManifest = PackageManifestPath(Path.Combine(directory, PublishDirectoryName));
        if (File.Exists(publishedManifest)) return publishedManifest;
        foreach (string package in Directory.EnumerateDirectories(directory, PackageDirectoryPrefix + "*"))
        {
            string manifest = PackageManifestPath(package);
            if (!File.Exists(manifest)) continue;
            packageDirectory = package;
            return manifest;
        }
        return null;
    }

    private static void EnsureSdkPackages(string feed)
    {
        Directory.CreateDirectory(feed);
        string bundledFeed = Path.Combine(AppContext.BaseDirectory, "extensions", "packages");
        if (!Directory.Exists(bundledFeed) || PathComparer.Equals(bundledFeed, feed)) return;
        foreach (string package in Directory.EnumerateFiles(bundledFeed, "LauncherGo.*.nupkg"))
            File.Copy(package, Path.Combine(feed, Path.GetFileName(package)), overwrite: true);
    }

    private string PluginPath(string id) => Path.Combine(Root, id);

    private static string ResolveInside(string root, string relativePath)
    {
        if (Path.IsPathRooted(relativePath)) throw new InvalidDataException(ServiceMessages.Get("ExtensionManagerExtensionFilePathsMustBeRelativeTo"));
        string fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        if (!fullPath.StartsWith(fullRoot, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new InvalidDataException(ServiceMessages.Get("ExtensionManagerExtensionFilePathsMustStayInsideThe"));
        return fullPath;
    }

    private void LoadState()
    {
        _enabled.Clear();
        _sources.Clear();
        try
        {
            var state = ReadState(StatePath);
            foreach (var pair in state.Enabled.Where(pair => IsExtensionId(pair.Key))) _enabled[pair.Key] = pair.Value;
            foreach (var pair in state.Sources.Where(pair => IsExtensionId(pair.Key))) _sources[pair.Key] = pair.Value;
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            Log("host", "Error", "扩展状态读取失败：" + ex.Message);
        }
    }

    private static StoreState ReadState(string path) =>
        File.Exists(path) ? JsonSerializer.Deserialize<StoreState>(File.ReadAllText(path), JsonOptions)
            ?? throw new JsonException(ServiceMessages.Format("ExtensionManagerExtensionStateIsEmpty", path)) : new([], []);

    private void SaveState() => WriteState(StatePath, new(new(_enabled), new(_sources)));

    private static void WriteState(string path, StoreState state)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(state, JsonOptions));
        File.Move(temporary, path, true);
    }

    private void CleanupPendingDeletes()
    {
        if (!Directory.Exists(Root)) return;
        foreach (string directory in Directory.EnumerateDirectories(Root, ".pending-delete-*", SearchOption.TopDirectoryOnly))
        {
            TryDeleteDirectory(directory);
        }
    }

    private void RestoreInterruptedUpdates()
    {
        const string prefix = ".previous-";
        foreach (var previous in Directory.GetDirectories(Root, prefix + "*"))
        {
            var id = Path.GetFileName(previous)[prefix.Length..];
            if (!IsExtensionId(id) || FindManifestPath(previous) == null) continue;
            var destination = PluginPath(id);
            if (Directory.Exists(destination) && !TryMoveToPendingDelete(destination, id))
                throw new IOException(ExtensionLayout.L("无法恢复扩展更新，请先关闭占用扩展的程序。", "Could not restore the previous extension. Close the program using its files."));
            Directory.Move(previous, destination);
        }
    }

    private bool MigrateLegacyRoot(string root, CancellationToken cancellationToken)
    {
        if (services.GetService<ILauncherPreferencesService>() is LauncherPreferencesService { UsesSeparateWorkspacePreferences: true })
            return false;
        if (PathComparer.Equals(root, LegacyRoot) || !Directory.Exists(LegacyRoot) ||
            File.Exists(Path.Combine(LegacyRoot, WorkspaceMarker))) return false;

        Directory.CreateDirectory(root);
        var oldState = ReadState(Path.Combine(LegacyRoot, "state.json"));
        string statePath = Path.Combine(root, "state.json");
        var state = ReadState(statePath);
        foreach (string directory in Directory.EnumerateDirectories(LegacyRoot))
        {
            string id = Path.GetFileName(directory);
            if (!IsExtensionId(id) || FindManifestPath(directory) is null) continue;
            CopyMissingDirectory(directory, Path.Combine(root, id), cancellationToken);
            if (oldState.Enabled.TryGetValue(id, out bool enabled)) state.Enabled.TryAdd(id, enabled);
            if (oldState.Sources.TryGetValue(id, out var source)) state.Sources.TryAdd(id, source);
        }
        string oldData = Path.Combine(LegacyRoot, "data");
        if (Directory.Exists(oldData))
            foreach (string directory in Directory.EnumerateDirectories(oldData))
                CopyMissingDirectory(directory, Path.Combine(root, "data", Path.GetFileName(directory)), cancellationToken);
        WriteState(statePath, state);
        MarkWorkspaceLayout(LegacyRoot);
        return true;
    }

    private static void MarkWorkspaceLayout(string root)
    {
        string marker = Path.Combine(root, WorkspaceMarker);
        if (!File.Exists(marker)) File.WriteAllText(marker, "1");
    }

    private static void CopyMissingDirectory(string source, string destination, CancellationToken cancellationToken)
    {
        if (Directory.Exists(destination)) return;
        string staging = Path.Combine(Path.GetDirectoryName(destination)!, ".staging-" + Guid.NewGuid().ToString("N"));
        try
        {
            CopyDirectory(source, staging, cancellationToken);
            Directory.Move(staging, destination);
        }
        finally { TryDeleteDirectory(staging); }
    }

    private void PruneMissingExtensions()
    {
        var changed = false;
        foreach (string id in _enabled.Keys.ToArray())
        {
            if (FindManifestPath(PluginPath(id)) is not null) continue;
            _enabled.TryRemove(id, out _);
            _sources.TryRemove(id, out _);
            _errors.TryRemove(id, out _);
            changed = true;
        }
        if (changed) SaveState();
    }

    private static async Task DeleteDirectoryWithRetryAsync(string directory, CancellationToken cancellationToken)
    {
        Exception? last = null;
        for (var attempt = 0; attempt < 6; attempt++)
        {
            try
            {
                if (!Directory.Exists(directory)) return;
                DeleteCopiedDirectory(directory);
                return;
            }
            catch (IOException ex) { last = ex; }
            catch (UnauthorizedAccessException ex) { last = ex; }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            await Task.Delay(TimeSpan.FromMilliseconds(100 * (attempt + 1)), cancellationToken).ConfigureAwait(false);
        }

        throw last ?? new IOException(ServiceMessages.Format("ExtensionManagerCouldNotRemoveTheExtensionDirectory", directory));
    }

    private bool TryMoveToPendingDelete(string directory, string extensionId)
    {
        string pending = Path.Combine(Root, $".pending-delete-{extensionId}-{Guid.NewGuid():N}");
        try
        {
            Directory.Move(directory, pending);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    private void Log(string id, string level, string message)
    {
        var entry = new ExtensionLogEntry(DateTimeOffset.Now, id, level, message);
        lock (_logs)
        {
            if (_logs.Count >= 3000) _logs.Dequeue();
            _logs.Enqueue(entry);
        }
    }

    private static void TryDeleteDirectory(string directory)
    {
        try { if (Directory.Exists(directory)) DeleteCopiedDirectory(directory); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static void DeleteCopiedDirectory(string directory)
    {
        try { Directory.Delete(directory, recursive: true); }
        catch (UnauthorizedAccessException) when (OperatingSystem.IsWindows())
        {
            var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (var file in new DirectoryInfo(directory).EnumerateFiles("*", options))
                if (file.IsReadOnly) file.IsReadOnly = false;
            Directory.Delete(directory, recursive: true);
        }
    }

    private static void CopyDirectory(string source, string destination, CancellationToken cancellationToken,
        bool skipBuildOutputs = false)
    {
        string relative = Path.GetRelativePath(source, destination);
        if (!Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new IOException(ServiceMessages.Get("ExtensionManagerTheExtensionInstallationDirectoryCannotBeInside"));
        CopyContents(new DirectoryInfo(source), destination);

        void CopyContents(DirectoryInfo directory, string target)
        {
            Directory.CreateDirectory(target);
            foreach (var entry in directory.EnumerateFileSystemInfos())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (entry.Name.Equals(".git", StringComparison.OrdinalIgnoreCase)) continue;
                string path = Path.Combine(target, entry.Name);
                if (entry is DirectoryInfo child)
                {
                    if (skipBuildOutputs && IsBuildDirectory(child.Name)) continue;
                    if (child.Attributes.HasFlag(FileAttributes.ReparsePoint))
                        throw new IOException(ServiceMessages.Format("ExtensionManagerTheExtensionDirectoryContainsADirectoryLink", child.FullName));
                    CopyContents(child, path);
                }
                else File.Copy(entry.FullName, path);
            }
        }
    }

    private static bool IsBuildDirectory(string name) =>
        name.Equals("bin", StringComparison.OrdinalIgnoreCase) || name.Equals("obj", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("publish", StringComparison.OrdinalIgnoreCase) || name.Equals(PublishDirectoryName, StringComparison.OrdinalIgnoreCase);

    private static async Task RunProcessAsync(string fileName, IEnumerable<string> arguments, string workingDirectory, CancellationToken cancellationToken,
        Uri? catalogRemote = null)
    {
        var startInfo = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.Environment["GIT_TERMINAL_PROMPT"] = "0";
        if (fileName == "dotnet")
        {
            startInfo.Environment["DOTNET_CLI_FORCE_UTF8_ENCODING"] = "1";
            startInfo.StandardOutputEncoding = Encoding.UTF8;
            startInfo.StandardErrorEncoding = Encoding.UTF8;
        }
        // Git for Windows does not automatically use the system proxy used to read the catalog.
        if (catalogRemote?.Scheme == Uri.UriSchemeHttps && !startInfo.Environment.Keys.Any(key =>
                key.Equals("HTTPS_PROXY", StringComparison.OrdinalIgnoreCase) || key.Equals("ALL_PROXY", StringComparison.OrdinalIgnoreCase)) &&
            HttpClient.DefaultProxy.GetProxy(catalogRemote) is { } proxy && proxy != catalogRemote)
            startInfo.Environment["HTTPS_PROXY"] = proxy.AbsoluteUri;
        foreach (string argument in arguments) startInfo.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = startInfo };
        if (!process.Start()) throw new InvalidOperationException(ServiceMessages.Format("ExtensionManagerCouldNotStart", fileName));
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var error = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            string standardOutput = await output.ConfigureAwait(false);
            string standardError = await error.ConfigureAwait(false);
            if (process.ExitCode != 0)
            {
                string detail = string.IsNullOrWhiteSpace(standardError) ? standardOutput : standardError;
                if (detail.Length > 4000) detail = detail[^4000..];
                throw new InvalidOperationException(ServiceMessages.Format("ExtensionManagerFailedWithExitCode", fileName, process.ExitCode, detail.Trim()));
            }
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { }
            throw;
        }
    }

    private sealed record StoreState(Dictionary<string, bool> Enabled, Dictionary<string, string> Sources);
    private sealed record Runtime(string Id, string Name, ExtensionLoadContext LoadContext, ILauncherGoExtension Extension,
        ILauncherGoExtensionApi Api, IReadOnlyList<LauncherGoExtensionPage> Pages);

    internal sealed class ExtensionApi : ILauncherGoExtensionApi
    {
        private readonly IServiceProvider _provider;
        private readonly Action<string, string> _log;

        public ExtensionApi(IServiceProvider provider, string id, string dataDirectory, Action<string, string> log)
        {
            _provider = provider;
            ExtensionId = id;
            DataDirectory = dataDirectory;
            _log = log;
        }

        public string ExtensionId { get; }
        public string DataDirectory { get; }
        public string GetProfileDataDirectory(LauncherGo.Domains.Models.InstanceProfile profile) =>
            WorkspacePathHelper.ResolveProfileDataPath(profile.DirectoryPath);
        public IReadOnlyList<LauncherGo.Domains.Models.ServerBridgeEvent> GetBridgeEvents(string profileId) =>
            GetService<ServerBridgeStateStore>().GetEvents(profileId);
        public bool CanRelayText(string sender, string text) => !ServerLogPrivacyFilter.ShouldSuppressRelayParts(sender, text);
        public IServiceProvider Services => _provider;
        public IInstanceProfileService Instances => GetService<IInstanceProfileService>();
        public IInstanceServerConfigService Configurations => GetService<IInstanceServerConfigService>();
        public IServerProcessService Servers => GetService<IServerProcessService>();
        public IServerAuthService Authentication => GetService<IServerAuthService>();
        public IServerBridgeService ServerBridge => GetService<IServerBridgeService>();
        public IInstanceHookService Webhooks => GetService<IInstanceHookService>();
        public IMcpService Mcp => GetService<IMcpService>();
        public IFrpService Frp => GetService<IFrpService>();
        public IEasyTierService EasyTier => GetService<IEasyTierService>();
        public IAutomationService Automation => GetService<IAutomationService>();
        public IAutomationSettingsService AutomationSettings => GetService<IAutomationSettingsService>();
        public IInstanceModService Mods => GetService<IInstanceModService>();
        public IInstanceSaveService Saves => GetService<IInstanceSaveService>();
        public IModUpdateService ModUpdates => GetService<IModUpdateService>();
        public IServerPackageService ServerPackages => GetService<IServerPackageService>();
        public IServerTransport ServerTransport => GetService<IServerTransport>();

        public T GetService<T>() where T : notnull => _provider.GetService<T>()
            ?? throw new InvalidOperationException(ServiceMessages.Format("ExtensionManagerTheHostHasNotRegisteredService", typeof(T).FullName));

        public void Log(string message, string level = "Information") => _log(message, level);
    }

    internal static void RetireLegacyPortableHostPolicy(string appDirectory, string runtimeDirectory)
    {
        const string fileName = "hostpolicy.dll";
        string localPolicy = Path.Combine(appDirectory, fileName);
        string activePolicy = Path.Combine(runtimeDirectory, fileName);
        if (!File.Exists(localPolicy) || PathComparer.Equals(localPolicy, activePolicy) || !File.Exists(activePolicy)) return;

        // A portable ZIP may be extracted over an older self-contained release, including by its updater.
        string marker = Path.Combine(appDirectory, "launchergo-package-kind.txt");
        if (!File.Exists(marker) || !string.Equals(File.ReadAllText(marker).Trim(), "Portable", StringComparison.OrdinalIgnoreCase)) return;
        try { File.Move(localPolicy, localPolicy + ".launchergo-old", overwrite: true); }
        catch (FileNotFoundException) when (!File.Exists(localPolicy)) { } // Another launcher completed the migration.
    }

    private sealed class ExtensionLoadContext : AssemblyLoadContext
    {
        private static readonly string[] SharedAssemblyNames =
        [
            "LauncherGo.PluginSdk", "LauncherGo.Abstractions", "LauncherGo.Domains", "Avalonia",
            "Microsoft.Extensions", "System", "netstandard"
        ];
        private readonly AssemblyDependencyResolver _resolver;

        public ExtensionLoadContext(string assemblyPath) : base(isCollectible: true) => _resolver = new(assemblyPath);

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (SharedAssemblyNames.Any(name => assemblyName.Name == name || assemblyName.Name?.StartsWith(name + ".", StringComparison.Ordinal) == true))
                return null;
            string? path = _resolver.ResolveAssemblyToPath(assemblyName);
            return path == null ? null : LoadFromAssemblyPath(path);
        }

        protected override nint LoadUnmanagedDll(string unmanagedDllName)
        {
            string? path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
            return path == null ? nint.Zero : LoadUnmanagedDllFromPath(path);
        }
    }
}
