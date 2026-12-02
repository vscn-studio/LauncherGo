using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.RegularExpressions;
using LauncherGo.Abstractions.Services;
using LauncherGo.PluginSdk;
using LauncherGo.Services.Paths;
using Microsoft.Extensions.DependencyInjection;

namespace LauncherGo.Services.Extensions;

public sealed class ExtensionManager(IServiceProvider services) : IExtensionManager
{
    public const string ManifestFileName = "launchergo-extension.json";
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };
    private static readonly Regex IdPattern = new("^[a-z0-9][a-z0-9.-]{1,63}$", RegexOptions.CultureInvariant);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<string, Runtime> _running = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _errors = new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<ExtensionLogEntry> _logs = new();
    private readonly Dictionary<string, bool> _enabled = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _sources = new(StringComparer.OrdinalIgnoreCase);
    private bool _initialized;

    private static string Root => Path.Combine(LauncherPathHelper.AppRoot, "extensions");
    private static string StatePath => Path.Combine(Root, "state.json");

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_initialized) return;
            Directory.CreateDirectory(Root);
            CleanupPendingDeletes();
            LoadState();
            PruneMissingExtensions();
            _initialized = true;
            foreach (var id in _enabled.Where(pair => pair.Value).Select(pair => pair.Key).ToArray())
            {
                try { await StartLockedAsync(id, cancellationToken).ConfigureAwait(false); }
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
            foreach (string id in _running.Keys.ToArray())
            {
                try { await StopLockedAsync(id, cancellationToken).ConfigureAwait(false); }
                catch (Exception ex) { Log(id, "Error", ex.Message); }
            }
        }
        finally { _gate.Release(); }
    }

    public IReadOnlyList<ExtensionDescriptor> GetInstalled()
    {
        Directory.CreateDirectory(Root);
        var descriptors = new List<ExtensionDescriptor>();
        foreach (var directory in Directory.EnumerateDirectories(Root).Where(path => !Path.GetFileName(path).StartsWith(".", StringComparison.Ordinal)))
        {
            if (FindManifestPath(directory) is null)
                continue;
            var id = Path.GetFileName(directory);
            try
            {
                var manifest = ReadManifest(directory);
                bool enabled = _enabled.GetValueOrDefault(manifest.Id);
                descriptors.Add(new(manifest.Id, manifest.Name, manifest.Version, manifest.Description, manifest.Author,
                    _sources.GetValueOrDefault(manifest.Id, ""), enabled, _running.ContainsKey(manifest.Id), _errors.GetValueOrDefault(manifest.Id)));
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
        .SelectMany(runtime => runtime.Pages.Select(page => new ExtensionPageLink(runtime.Id, runtime.Name, page)))
        .OrderBy(page => page.ExtensionName, StringComparer.CurrentCultureIgnoreCase)
        .ThenBy(page => page.Page.Title, StringComparer.CurrentCultureIgnoreCase)
        .ToArray();

    public Avalonia.Controls.Control CreatePage(string extensionId, string pageId, ILauncherGoExtensionUi ui)
    {
        if (!_running.TryGetValue(extensionId, out var runtime))
            throw new InvalidOperationException($"扩展未运行：{extensionId}");
        if (!runtime.Pages.Any(page => page.Id == pageId))
            throw new InvalidOperationException($"扩展页面不存在：{extensionId}/{pageId}");
        return runtime.Extension.CreatePage(pageId, runtime.Api, ui);
    }

    public IReadOnlyList<ExtensionLogEntry> GetLogs()
    {
        lock (_logs) return _logs.ToArray();
    }

    public async Task InstallFromGitAsync(string repository, string? branch = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(repository)) throw new ArgumentException("Git 仓库地址不能为空。", nameof(repository));
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        string? staging = null;
        try
        {
            Directory.CreateDirectory(Root);
            staging = Path.Combine(Root, ".staging-" + Guid.NewGuid().ToString("N"));
            var arguments = new List<string> { "clone", "--depth", "1" };
            if (!string.IsNullOrWhiteSpace(branch))
            {
                arguments.Add("--branch");
                arguments.Add(branch.Trim());
            }
            arguments.Add(repository.Trim());
            arguments.Add(staging);
            await RunProcessAsync("git", arguments, Root, cancellationToken).ConfigureAwait(false);
            await InstallStagedAsync(staging, repository.Trim(), cancellationToken).ConfigureAwait(false);
            staging = null;
        }
        finally
        {
            if (staging != null && Directory.Exists(staging)) Directory.Delete(staging, true);
            _gate.Release();
        }
    }

    public async Task InstallFromDirectoryAsync(string directory, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException(directory);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        string? staging = null;
        try
        {
            Directory.CreateDirectory(Root);
            staging = Path.Combine(Root, ".staging-" + Guid.NewGuid().ToString("N"));
            CopyDirectory(directory, staging);
            if (!File.Exists(Path.Combine(staging, ManifestFileName)))
                throw new FileNotFoundException($"缺少 {ManifestFileName} 扩展清单。", Path.Combine(directory, ManifestFileName));
            await InstallStagedAsync(staging, Path.GetFullPath(directory), cancellationToken).ConfigureAwait(false);
            staging = null;
        }
        finally
        {
            if (staging != null && Directory.Exists(staging)) Directory.Delete(staging, true);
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
            if (!_enabled.GetValueOrDefault(id)) throw new InvalidOperationException("请先启用扩展。 ");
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
            _enabled.Remove(id);
            _sources.Remove(id);
            _errors.Remove(id);
            SaveState();
            Log(id, "Information", "扩展已卸载。");
        }
        finally { _gate.Release(); }
    }

    private async Task InstallStagedAsync(string staging, string source, CancellationToken cancellationToken)
    {
        var manifest = ReadManifest(staging);
        if (!string.IsNullOrWhiteSpace(manifest.ProjectFile))
        {
            string project = ResolveInside(staging, manifest.ProjectFile);
            if (!File.Exists(project)) throw new FileNotFoundException("扩展项目文件不存在。", project);
            string publishDirectory = Path.Combine(staging, ".launchergo-publish");
            string feed = Path.Combine(Root, "packages");
            EnsureSdkPackages(feed);
            await RunProcessAsync("dotnet", ["publish", project, "--configuration", "Release", "--output", publishDirectory,
                "--source", feed, "--source", "https://api.nuget.org/v3/index.json"],
                staging, cancellationToken).ConfigureAwait(false);
            File.Copy(Path.Combine(staging, ManifestFileName), Path.Combine(publishDirectory, ManifestFileName), overwrite: true);
        }
        string assemblyRoot = GetAssemblyRoot(staging, manifest);
        string assemblyPath = ResolveInside(assemblyRoot, manifest.EntryAssembly);
        if (!File.Exists(assemblyPath)) throw new FileNotFoundException("扩展入口程序集不存在。", assemblyPath);

        string destination = PluginPath(manifest.Id);
        if (Directory.Exists(destination))
        {
            if (FindManifestPath(destination) is not null || _running.ContainsKey(manifest.Id))
                throw new InvalidOperationException($"扩展已安装：{manifest.Id}");
            await DeleteDirectoryWithRetryAsync(destination, cancellationToken).ConfigureAwait(false);
        }
        Directory.Move(staging, destination);
        _enabled[manifest.Id] = false;
        _sources[manifest.Id] = source;
        SaveState();
        Log(manifest.Id, "Information", $"已安装 {manifest.Name} {manifest.Version}。");
    }

    private async Task StartLockedAsync(string id, CancellationToken cancellationToken)
    {
        if (_running.ContainsKey(id)) return;
        string pluginPath = PluginPath(id);
        var manifest = ReadManifest(pluginPath);
        if (!string.Equals(manifest.Id, id, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("扩展目录名称与清单 ID 不一致。");

        string assemblyRoot = GetAssemblyRoot(pluginPath, manifest);
        string assemblyPath = ResolveInside(assemblyRoot, manifest.EntryAssembly);
        var loadContext = new ExtensionLoadContext(assemblyPath);
        ILauncherGoExtension? extension = null;
        try
        {
            var assembly = loadContext.LoadFromAssemblyPath(assemblyPath);
            Type? entryType = manifest.EntryType is { Length: > 0 } typeName
                ? assembly.GetType(typeName, throwOnError: false, ignoreCase: false)
                : assembly.GetTypes().SingleOrDefault(type => !type.IsAbstract && typeof(ILauncherGoExtension).IsAssignableFrom(type));
            if (entryType == null || !typeof(ILauncherGoExtension).IsAssignableFrom(entryType) || entryType.IsAbstract)
                throw new InvalidDataException("扩展入口类型必须实现 ILauncherGoExtension。");
            extension = Activator.CreateInstance(entryType) as ILauncherGoExtension
                ?? throw new InvalidDataException("扩展入口类型需要公开的无参数构造函数。");
            var api = new ExtensionApi(services, manifest.Id, Path.Combine(Root, "data", manifest.Id), (message, level) => Log(manifest.Id, level, message));
            Directory.CreateDirectory(api.DataDirectory);
            await extension.StartAsync(api, cancellationToken).ConfigureAwait(false);
            var pages = extension.GetPages();
            if (pages.Any(page => string.IsNullOrWhiteSpace(page.Id) || string.IsNullOrWhiteSpace(page.Title)) ||
                pages.Select(page => page.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != pages.Count)
                throw new InvalidDataException("扩展页面 ID 必须唯一，且页面标题不能为空。");
            _running[id] = new Runtime(id, manifest.Name, loadContext, extension, api, pages.ToArray());
            _errors.Remove(id);
            Log(id, "Information", "扩展已启动。");
        }
        catch (Exception ex)
        {
            if (extension != null)
            {
                try { await extension.StopAsync(CancellationToken.None).ConfigureAwait(false); }
                catch (Exception stopError) { Log(id, "Error", stopError.Message); }
            }
            loadContext.Unload();
            _errors[id] = ex.Message;
            Log(id, "Error", ex.Message);
            throw;
        }
    }

    private async Task StopLockedAsync(string id, CancellationToken cancellationToken)
    {
        if (!_running.Remove(id, out var runtime)) return;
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
        if (!IdPattern.IsMatch(extensionId)) throw new ArgumentException("扩展 ID 格式无效。", nameof(extensionId));
        if (FindManifestPath(PluginPath(extensionId)) is null)
            throw new DirectoryNotFoundException($"扩展未安装：{extensionId}");
        return extensionId;
    }

    private static ExtensionManifest ReadManifest(string directory)
    {
        string path = FindManifestPath(directory)
            ?? throw new FileNotFoundException($"缺少 {ManifestFileName} 扩展清单。", Path.Combine(directory, ManifestFileName));
        if (new FileInfo(path).Length > 64 * 1024) throw new InvalidDataException("扩展清单超过 64 KiB。");
        var manifest = JsonSerializer.Deserialize<ExtensionManifest>(File.ReadAllText(path), JsonOptions)
            ?? throw new InvalidDataException("扩展清单为空。");
        if (manifest.ApiVersion != 1) throw new InvalidDataException($"不支持扩展 API 版本：{manifest.ApiVersion}");
        if (!IdPattern.IsMatch(manifest.Id) || string.IsNullOrWhiteSpace(manifest.Name) || string.IsNullOrWhiteSpace(manifest.Version) ||
            string.IsNullOrWhiteSpace(manifest.EntryAssembly))
            throw new InvalidDataException("扩展清单需要有效的 id、name、version 和 entryAssembly。");
        return manifest;
    }

    private static string GetAssemblyRoot(string pluginPath, ExtensionManifest manifest) =>
        string.IsNullOrWhiteSpace(manifest.ProjectFile) ? pluginPath : Path.Combine(pluginPath, ".launchergo-publish");

    private static string? FindManifestPath(string directory)
    {
        string rootManifest = Path.Combine(directory, ManifestFileName);
        if (File.Exists(rootManifest)) return rootManifest;
        string publishedManifest = Path.Combine(directory, ".launchergo-publish", ManifestFileName);
        return File.Exists(publishedManifest) ? publishedManifest : null;
    }

    private static void EnsureSdkPackages(string feed)
    {
        Directory.CreateDirectory(feed);
        string bundledFeed = Path.Combine(AppContext.BaseDirectory, "extensions", "packages");
        if (!Directory.Exists(bundledFeed)) return;
        foreach (string package in Directory.EnumerateFiles(bundledFeed, "LauncherGo.*.nupkg"))
            File.Copy(package, Path.Combine(feed, Path.GetFileName(package)), overwrite: true);
    }

    private string PluginPath(string id) => Path.Combine(Root, id);

    private static string ResolveInside(string root, string relativePath)
    {
        if (Path.IsPathRooted(relativePath)) throw new InvalidDataException("扩展文件路径必须相对于扩展目录。");
        string fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        if (!fullPath.StartsWith(fullRoot, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new InvalidDataException("扩展文件路径不能离开扩展目录。");
        return fullPath;
    }

    private void LoadState()
    {
        _enabled.Clear();
        _sources.Clear();
        if (!File.Exists(StatePath)) return;
        try
        {
            var state = JsonSerializer.Deserialize<StoreState>(File.ReadAllText(StatePath), JsonOptions);
            if (state == null) return;
            foreach (var pair in state.Enabled) _enabled[pair.Key] = pair.Value;
            foreach (var pair in state.Sources) _sources[pair.Key] = pair.Value;
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            Log("host", "Error", "扩展状态读取失败：" + ex.Message);
        }
    }

    private void SaveState()
    {
        Directory.CreateDirectory(Root);
        string temporary = StatePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(new StoreState(_enabled, _sources), JsonOptions));
        File.Move(temporary, StatePath, true);
    }

    private static void CleanupPendingDeletes()
    {
        if (!Directory.Exists(Root)) return;
        foreach (string directory in Directory.EnumerateDirectories(Root, ".pending-delete-*", SearchOption.TopDirectoryOnly))
        {
            try { Directory.Delete(directory, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private void PruneMissingExtensions()
    {
        var changed = false;
        foreach (string id in _enabled.Keys.ToArray())
        {
            if (FindManifestPath(PluginPath(id)) is not null) continue;
            _enabled.Remove(id);
            _sources.Remove(id);
            _errors.Remove(id);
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
                Directory.Delete(directory, recursive: true);
                return;
            }
            catch (IOException ex) { last = ex; }
            catch (UnauthorizedAccessException ex) { last = ex; }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            await Task.Delay(TimeSpan.FromMilliseconds(100 * (attempt + 1)), cancellationToken).ConfigureAwait(false);
        }

        throw last ?? new IOException($"无法删除扩展目录：{directory}");
    }

    private static bool TryMoveToPendingDelete(string directory, string extensionId)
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

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var directory in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
        {
            if (ShouldSkipCopiedPath(directory, source)) continue;
            Directory.CreateDirectory(Path.Combine(destination, Path.GetRelativePath(source, directory)));
        }
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            if (ShouldSkipCopiedPath(file, source)) continue;
            string target = Path.Combine(destination, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    private static bool ShouldSkipCopiedPath(string path, string source)
    {
        var relative = Path.GetRelativePath(source, path);
        return relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(segment => segment.Equals(".git", StringComparison.OrdinalIgnoreCase) ||
                            segment.Equals("bin", StringComparison.OrdinalIgnoreCase) ||
                            segment.Equals("obj", StringComparison.OrdinalIgnoreCase) ||
                            segment.Equals("publish", StringComparison.OrdinalIgnoreCase) ||
                            segment.Equals(".launchergo-publish", StringComparison.OrdinalIgnoreCase));
    }

    private static async Task RunProcessAsync(string fileName, IEnumerable<string> arguments, string workingDirectory, CancellationToken cancellationToken)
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
        foreach (string argument in arguments) startInfo.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = startInfo };
        if (!process.Start()) throw new InvalidOperationException($"无法启动 {fileName}。");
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
                throw new InvalidOperationException($"{fileName} 执行失败（{process.ExitCode}）：{detail.Trim()}");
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

    private sealed class ExtensionApi : ILauncherGoExtensionApi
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
            ?? throw new InvalidOperationException($"宿主未注册服务：{typeof(T).FullName}");

        public void Log(string message, string level = "Information") => _log(message, level);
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
