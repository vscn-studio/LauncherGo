using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Downloads;

namespace LauncherGo.Services;

internal sealed partial class StratumInstallation(ILauncherPreferencesService preferences, IGameRuntimePicker? runtimePicker = null)
{
    private const string ReleasesApi = "https://api.github.com/repos/StratumServer/Stratum/releases/";
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromMinutes(10), DefaultRequestHeaders = { { "User-Agent", "LauncherGo" } } };
    private static readonly SemaphoreSlim InstallGate = new(1, 1);
    public static string Executable => OperatingSystem.IsWindows() ? "StratumServer.exe" : "StratumServer";
    private static string Rid => OperatingSystem.IsWindows() ? "win-x64" : "linux-x64";

    [GeneratedRegex(@"^(?<base>\d+(?:\.\d+){1,3}(?:-[a-z0-9.-]+)?)-stratum\.\d+(?:\.\d+)*(?:-[a-z0-9.-]+)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex VersionPattern();
    public static string BaseVersion(string build) =>
        VersionPattern().Match(build) is { Success: true } match ? match.Groups["base"].Value
            : throw new InvalidDataException(ServiceMessages.Format("StratumInstallationInvalidStratumVersion", build));

    private static string Root(LauncherPreferences prefs) => Path.Combine(prefs.ServerDirectory, "stratum");
    public static string Resolve(string serverDirectory, string version, string build)
    {
        if (BaseVersion(build) != version) throw new InvalidDataException(ServiceMessages.Get("StratumInstallationStratumBaseVersionMismatch"));
        var path = BuildPath(serverDirectory, build);
        if (!IsPrepared(path, build)) throw new DirectoryNotFoundException(ServiceMessages.Format("StratumInstallationInstallStratumFirst", build));
        return path;
    }

    internal static string BuildPath(string serverDirectory, string build)
    {
        BaseVersion(build);
        return Path.Combine(serverDirectory, "stratum", build);
    }

    private static bool IsPrepared(string path, string build)
    {
        // Upstream's --stratum-refresh appends a nonce to the patch stamp.
        bool MatchesStamp(string name, string expected)
        {
            var file = Path.Combine(path, name);
            if (!File.Exists(file)) return false;
            var value = File.ReadAllText(file).Trim();
            return value == expected || name == ".stratum-patched-files" && value.StartsWith(expected + ":refresh:", StringComparison.Ordinal);
        }
        return File.Exists(Path.Combine(path, Executable)) && File.Exists(Path.Combine(path, "VintagestoryLib.dll")) &&
            File.Exists(Path.Combine(path, "VintagestoryAPI.dll")) && Directory.Exists(Path.Combine(path, "assets")) &&
            MatchesStamp(".stratum-base", BaseVersion(build)) && MatchesStamp(".stratum-patched-files", build);
    }

    public IReadOnlyList<StratumBuildInfo> Builds()
    {
        var root = Root(preferences.Load());
        return Directory.Exists(root) ? Directory.GetDirectories(root)
            .Where(p => VersionPattern().IsMatch(Path.GetFileName(p)) && IsPrepared(p, Path.GetFileName(p)))
            .Select(p => new StratumBuildInfo(Path.GetFileName(p), BaseVersion(Path.GetFileName(p)), p))
            .OrderByDescending(b => b.Build, StringComparer.Ordinal).ToArray() : [];
    }

    public static bool IsPackage(string name) => name.StartsWith("stratum-", StringComparison.OrdinalIgnoreCase) &&
        name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);

    internal static StratumRelease? ReleaseForPlatform(JsonElement release, string rid)
    {
        if (release.TryGetProperty("draft", out var draft) && draft.GetBoolean()) return null;
        var build = release.GetProperty("tag_name").GetString()?.TrimStart('v');
        if (build == null || !VersionPattern().IsMatch(build)) return null;
        var name = $"stratum-{build}-{rid}.zip";
        foreach (var asset in release.GetProperty("assets").EnumerateArray())
        {
            if (asset.GetProperty("name").GetString() != name) continue;
            var digest = asset.TryGetProperty("digest", out var hash) ? hash.GetString() : null;
            if (digest == null || !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) return null;
            var version = BaseVersion(build);
            // The upstream 1.22.3 line introduced --stratum-prepare-only in revision 16-indev.4.
            var revision = build[(version.Length + "-stratum.".Length)..];
            bool legacy = build == "1.22.1-stratum.1" || version == "1.22.3" && LauncherUpdateService.CompareVersions(revision, "16-indev.4") < 0;
            return new(build, version, rid, release.GetProperty("prerelease").GetBoolean(), asset.GetProperty("size").GetInt64(),
                asset.GetProperty("url").GetString()!, asset.GetProperty("browser_download_url").GetString()!, digest, !legacy);
        }
        return null;
    }

    public async Task<IReadOnlyList<StratumRelease>> GetReleasesAsync(CancellationToken token)
    {
        var proxy = preferences.Load().GitHubProxy;
        var result = new List<StratumRelease>();
        for (int page = 1; ; page++)
        {
            var url = $"{ReleasesApi.TrimEnd('/')}?per_page=100&page={page}";
            var releases = await Client.GetFromJsonAsync<JsonElement>(LauncherUpdateService.BuildProxyUrl(url, proxy), token).ConfigureAwait(false);
            foreach (var release in releases.EnumerateArray())
                if (ReleaseForPlatform(release, Rid) is { } item) result.Add(item);
            if (releases.GetArrayLength() < 100) return result;
        }
    }

    public async Task<string> InstallAsync(string? source, CancellationToken token = default,
        IProgress<DownloadProgress>? transfer = null, StratumRelease? selected = null)
    {
        var prefs = preferences.Load();
        var root = Directory.CreateDirectory(Root(prefs)).FullName;
        await InstallGate.WaitAsync(token).ConfigureAwait(false);
        var stage = Path.Combine(root, ".install-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(stage);
            string? expected = selected?.Build;
            if (source == null || Directory.Exists(source) && !File.Exists(Path.Combine(source, Executable)))
            {
                if (source != null)
                {
                    expected = ReadCheckoutVersion(source);
                    if (IsPrepared(Path.Combine(root, expected), expected)) return expected;
                }
                var local = source == null ? null : Path.Combine(source, "release-out", $"stratum-{expected}-{Rid}.zip");
                if (local != null && File.Exists(local)) source = local;
                else
                {
                    if (selected == null)
                    {
                        var api = ReleasesApi + (expected == null ? "latest" : "tags/v" + expected);
                        var release = await Client.GetFromJsonAsync<JsonElement>(LauncherUpdateService.BuildProxyUrl(api, prefs.GitHubProxy), token);
                        selected = ReleaseForPlatform(release, Rid) ?? throw new InvalidDataException(ServiceMessages.Format("StratumInstallationNoVerifiedStratumReleaseAsset", Rid));
                    }
                    expected = selected.Build;
                    BaseVersion(expected);
                    if (IsPrepared(Path.Combine(root, expected), expected)) return expected;
                    var name = $"stratum-{expected}-{Rid}.zip";
                    source = Path.Combine(stage, name);
                    await DownloadAssetAsync(selected, source, prefs.GitHubProxy, token, transfer);
                }
            }

            transfer?.Report(DownloadProgress.Preparing);
            var install = Directory.CreateDirectory(Path.Combine(stage, "server")).FullName;
            if (Directory.Exists(source))
            {
                foreach (var name in new[] { Executable, "StratumServer.dll", "StratumServer.deps.json",
                             "StratumServer.runtimeconfig.json", "LICENSE", "NOTICE.md", "README.md" })
                {
                    var path = Path.Combine(source, name);
                    if (File.Exists(path)) File.Copy(path, Path.Combine(install, name));
                }
            }
            else
            {
                var name = Path.GetFileName(source) ?? "";
                var suffix = "-" + Rid + ".zip";
                if (!IsPackage(name) || !name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(ServiceMessages.Format("StratumInstallationSelectAStratumZIP", Rid));
                expected = name[8..^suffix.Length];
                BaseVersion(expected);
                ZipFile.ExtractToDirectory(source!, install);
            }
            var exe = Path.Combine(install, Executable);
            if (!File.Exists(exe)) throw new FileNotFoundException(ServiceMessages.Get("StratumInstallationStratumServerWasNotFoundInTheRelease"), exe);
            if (OperatingSystem.IsLinux()) File.SetUnixFileMode(exe, File.GetUnixFileMode(exe) | UnixFileMode.UserExecute);
            var runtime = await GameRuntime.ResolveAsync(exe, runtimePicker, token).ConfigureAwait(false);
            var probe = await RunAsync(exe, runtime, token, "--stratum-version");
            var build = probe.Split('\n').Select(s => s.Trim()).FirstOrDefault(s => s.StartsWith("Stratum ", StringComparison.Ordinal))?[8..]
                ?? throw new InvalidDataException(ServiceMessages.Get("StratumInstallationStratumDidNotReportABuildVersion"));
            var version = BaseVersion(build);
            if (expected != null && build != expected || !probe.Split('\n').Any(l => l.Trim() == "Base game: Vintage Story " + version))
                throw new InvalidDataException(ServiceMessages.Get("StratumInstallationStratumReleaseVersionAndBaseGameDo"));
            var destination = Path.Combine(root, build);
            if (IsPrepared(destination, build)) return build;
            var help = await RunAsync(exe, runtime, token, "--stratum-help");
            if (!help.Contains("--stratum-prepare-only", StringComparison.Ordinal) || !help.Contains("--stratum-skip-bootstrap", StringComparison.Ordinal))
                throw new NotSupportedException(ServiceMessages.Format("StratumInstallationDoesNotSupportSeparateBootstrapPreparation", build));
            var vanilla = $"vs_server_{Rid}_{version}." + (OperatingSystem.IsWindows() ? "zip" : "tar.gz");
            if (File.Exists(Path.Combine(prefs.ServerDirectory, vanilla)))
                File.Copy(Path.Combine(prefs.ServerDirectory, vanilla), Path.Combine(Directory.CreateDirectory(Path.Combine(install, ".vanilla-cache")).FullName, vanilla));
            await RunAsync(exe, runtime, token, "--stratum-prepare-only", "--dataPath", Path.Combine(stage, "data"));
            if (!IsPrepared(install, build)) throw new InvalidDataException(ServiceMessages.Get("StratumInstallationStratumDidNotPrepareThePatchedServer"));
            // Leave the downloaded archive and duplicate extraction in staging, outside the installed build.
            var cache = Path.Combine(install, ".vanilla-cache");
            if (Directory.Exists(cache)) Directory.Move(cache, Path.Combine(stage, "bootstrap-cache"));
            token.ThrowIfCancellationRequested();
            using var publishLock = CacheDirectoryLease.EnterRoot(root, wait: true, token);
            if (IsPrepared(destination, build)) return build;
            var previous = Path.Combine(root, $".incomplete-{build}-{Guid.NewGuid():N}");
            if (Directory.Exists(destination)) Directory.Move(destination, previous);
            try { Directory.Move(install, destination); }
            catch
            {
                if (Directory.Exists(previous)) Directory.Move(previous, destination);
                throw;
            }
            return build;
        }
        finally
        {
            try { if (Directory.Exists(stage)) Directory.Delete(stage, true); }
            finally { InstallGate.Release(); }
        }
    }

    private static async Task DownloadAssetAsync(StratumRelease asset, string destination, GitHubProxyKind proxy,
        CancellationToken token, IProgress<DownloadProgress>? transfer)
    {
        var url = proxy == GitHubProxyKind.Direct ? asset.AssetUrl + "?download=1"
            : LauncherUpdateService.BuildProxyUrl(asset.DownloadUrl, proxy);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromMinutes(10));
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.ParseAdd("application/octet-stream");
        using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
        response.EnsureSuccessStatusCode();
        await using (var output = File.Create(destination))
            await HttpDownloadStream.CopyAsync(response.Content, output, limit.Token, transfer, expectedSize: asset.SizeBytes);
        transfer?.Report(DownloadProgress.Preparing);
        await using var input = File.OpenRead(destination);
        var digest = "sha256:" + Convert.ToHexString(await SHA256.HashDataAsync(input, limit.Token));
        if (!digest.Equals(asset.Digest, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(ServiceMessages.Get("StratumInstallationStratumSHAMismatch"));
    }

    private static string ReadCheckoutVersion(string directory)
    {
        var path = Path.Combine(directory, "sources", "VintagestoryLib", "Vintagestory.Server", "StratumInfo.cs");
        if (!File.Exists(path)) throw new InvalidDataException(ServiceMessages.Get("StratumInstallationSelectAStratumCheckoutOrReleaseFolder"));
        var source = File.ReadAllText(path);
        string Value(string key) => Regex.Match(source, "const string " + key + " = \"([^\"]*)\";").Groups[1].Value;
        var pre = Value("PreRelease");
        var build = Value("BaseGameVersion") + "-stratum." + Value("StratumRevision") + (pre.Length == 0 ? "" : "-" + pre);
        BaseVersion(build);
        return build;
    }

    private static async Task<string> RunAsync(string exe, GameRuntime runtime, CancellationToken token, params string[] args)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(15));
        var start = new ProcessStartInfo { WorkingDirectory = Path.GetDirectoryName(exe)!, UseShellExecute = false,
            CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        runtime.Configure(start, exe, args);
        using var process = Process.Start(start) ?? throw new IOException(ServiceMessages.Get("StratumInstallationCouldNotStartStratum"));
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(true);
            await process.WaitForExitAsync();
            throw;
        }
        var output = await stdout;
        var error = await stderr;
        if (process.ExitCode != 0) throw new InvalidOperationException($"Stratum ({process.ExitCode}): {error}\n{output}");
        return output;
    }
}
