using LauncherGo.PluginSdk.Hosting;
using System.Diagnostics;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services;

public sealed class FrpService : IFrpService
{
    private readonly Func<string> _root;
    private readonly Func<LauncherPreferences> _legacyPreferences;
    private readonly Action? _migrated;

    public FrpService(ILauncherPreferencesService preferences) : this(() => WorkspacePathHelper.FrpRoot, preferences.Load, () =>
    {
        var prefs = preferences.Load();
        prefs.Frp = new();
        prefs.AutoStartFrpOnLaunch = prefs.AutoStartThirdPartyFrpcOnLaunch = false;
        preferences.Save(prefs);
    }) { }

    internal FrpService(Func<string> root, Func<LauncherPreferences> legacyPreferences, Action? migrated = null)
    {
        _root = root;
        _legacyPreferences = legacyPreferences;
        _migrated = migrated;
    }

    private FrpProfileStore Store => new(_root(), _legacyPreferences, _migrated);
    public IReadOnlyList<FrpProfile> GetProfiles() => Store.Read();
    public FrpProfile AddProfile(string name, string? configPath = null) => Store.Add(name, configPath);
    public void UpdateProfile(FrpProfile original, FrpProfile updated) => Store.Update(original, updated);
    public string ResolvePath(string path) => Store.Resolve(path);

    public void UpdateConfigFile(string path, string expected, string updated)
    {
        var fullPath = ResolvePath(path);
        if (!File.Exists(fullPath)) throw new FileNotFoundException(ServiceMessages.Get("FrpFRPConfigurationFileNotFound"), fullPath);
        ServerConfigFileIO.UpdateTextFile(fullPath, current =>
        {
            if (current == updated) return null;
            if (current != expected) throw new IOException(ServiceMessages.Get("FrpAnotherProgramChangedTheFileReopenThe"));
            return updated;
        }, ConfigFilePermissions.Preserve);
    }

    private static string StateDirectory(FrpProfileStore store, Guid id) => store.Resolve(Path.Combine("processes", id.ToString("N")));
    private static string StateFile(string directory) => Path.Combine(directory, "process.json");

    // The executable can be shared by any number of profiles. Only a process started for this ID is controlled.
    private static Process? FindProcess(string directory)
    {
        var state = BackgroundHostFiles.Read<BackgroundHostState>(StateFile(directory));
        return state == null ? null : BackgroundHostFiles.ResolveProcess(state);
    }

    public FrpRuntimeStatus GetCurrentStatus(Guid id)
    {
        using var process = FindProcess(StateDirectory(Store, id));
        if (process == null) return new();
        try { return new FrpRuntimeStatus { IsRunning = true, ProcessId = process.Id, StartedAtUtc = process.StartTime.ToUniversalTime() }; }
        catch (InvalidOperationException) { return new(); }
    }

    internal static ProcessStartInfo LaunchInfo(FrpProfileStore store, FrpProfile profile)
    {
        string? configFile = profile.ConfigPath.Length == 0 ? null : store.Resolve(profile.ConfigPath);
        string arguments = profile.Arguments;
        if (arguments.Contains("{config}", StringComparison.Ordinal))
        {
            if (configFile == null || !File.Exists(configFile)) throw new FileNotFoundException(ServiceMessages.Get("FrpFRPConfigurationFileNotFound"), configFile);
            // The placeholder represents a single filename, including when its directory contains spaces.
            var quoted = "\"" + configFile.Replace("\"", "\\\"") + "\"";
            arguments = arguments.Replace("\"{config}\"", "{config}").Replace("{config}", quoted);
        }
        string exe = store.Resolve(profile.ExecutablePath);
        if (!File.Exists(exe)) throw new FileNotFoundException(ServiceMessages.Get("FrpSelectAnFRPExecutable"), exe);
        return new ProcessStartInfo(exe, arguments)
        {
            UseShellExecute = false, CreateNoWindow = true,
            WorkingDirectory = profile.WorkingDirectory.Length > 0 ? store.Resolve(profile.WorkingDirectory)
                : Path.GetDirectoryName(configFile ?? exe)!
        };
    }

    public async Task<bool> StartAsync(Guid id, CancellationToken token = default)
    {
        var store = Store;
        var directory = StateDirectory(store, id);
        using var guard = await BackgroundHostFiles.AcquireControlAsync(directory, token).ConfigureAwait(false);
        using var existing = FindProcess(directory);
        if (existing != null) return false;
        var profile = store.Read().FirstOrDefault(p => p.Id == id) ?? throw new InvalidOperationException(ServiceMessages.Get("FrpThisStartupConfigurationHasBeenRemoved"));
        token.ThrowIfCancellationRequested();
        var launch = LaunchInfo(store, profile);
        if (store.ClientTomlForLaunch(profile, launch) is { } configPath)
            FrpClientStatusPort.EnsureEnabled(configPath);
        var executable = launch.FileName;
        using var process = Process.Start(BackgroundProcessLauncher.Prepare(launch)) ?? throw new IOException(ServiceMessages.Get("FrpCouldNotStartFRP"));
        try
        {
            var state = BackgroundHostFiles.CaptureProcess(process, executable);
            await BackgroundHostFiles.WriteAsync(StateFile(directory), state).ConfigureAwait(false);
            await Task.Delay(400, token).ConfigureAwait(false);
            if (process.HasExited) throw new IOException(ServiceMessages.Format("FrpFRPExitedWithCodeCheckTheExecutable", process.ExitCode));
            // The main module can be missing while Windows initializes the child. Record a resolved symlink once it is available.
            if (process.MainModule?.FileName is { } actual && actual != state.ExecutablePath)
            {
                state.ExecutablePath = actual;
                await BackgroundHostFiles.WriteAsync(StateFile(directory), state).ConfigureAwait(false);
            }
            return true;
        }
        catch
        {
            await StopProcessAsync(process, CancellationToken.None).ConfigureAwait(false);
            File.Delete(StateFile(directory));
            throw;
        }
    }

    public Task StopAsync(Guid id, CancellationToken token = default) => StopAsync(id, false, token);

    public Task RemoveProfileAsync(Guid id, CancellationToken token = default) => StopAsync(id, true, token);

    private async Task StopAsync(Guid id, bool remove, CancellationToken token)
    {
        var store = Store;
        var directory = StateDirectory(store, id);
        using var guard = await BackgroundHostFiles.AcquireControlAsync(directory, token).ConfigureAwait(false);
        using var process = FindProcess(directory);
        if (process != null) await StopProcessAsync(process, token).ConfigureAwait(false);
        File.Delete(StateFile(directory));
        if (remove) store.Remove(id);
    }

    private static async Task StopProcessAsync(Process process, CancellationToken token)
    {
        if (process.HasExited) return;
        try { process.Kill(entireProcessTree: true); }
        catch (InvalidOperationException) when (process.HasExited) { return; }
        await process.WaitForExitAsync(token).WaitAsync(TimeSpan.FromSeconds(5), token).ConfigureAwait(false);
    }
}
