using System.Diagnostics;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk.Hosting;

namespace LauncherGo.Services;

// The room heartbeat, the MVL session and the core's output pipes all belong to the staged Host.
internal sealed class EasyTierHostService(ILauncherPreferencesService preferences) : IEasyTierService, IDisposable
{
    private readonly EasyTierService _binaries = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly object _monitorGate = new();
    private Task? _monitor;
    public event EventHandler<EasyTierRuntimeStatus>? StatusChanged;
    public string CoreExecutablePath => _binaries.CoreExecutablePath;
    public string CliExecutablePath => _binaries.CliExecutablePath;

    private static EasyTierHostSnapshot? Snapshot(string directory) =>
        BackgroundHostFiles.Read<EasyTierHostSnapshot>(EasyTierNetworkHost.StateFile(directory));

    private static Process? Host(EasyTierHostSnapshot? state)
    {
        if (state?.Host is not { } host || state.Room == null) return null;
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!string.Equals(Path.GetFileName(host.ExecutablePath), ServerRelayProtocol.ServerHostExecutableName, comparison)) return null;
        return BackgroundHostFiles.ResolveProcess(host);
    }

    public EasyTierRuntimeStatus GetCurrentStatus()
    {
        var state = Snapshot(EasyTierNetworkHost.DirectoryPath);
        using var host = Host(state);
        return host == null ? new() { ExecutablePath = CoreExecutablePath, LastError = state?.Room?.LastError ?? "" } : state!.Room;
    }

    public Task ImportCoreExecutableAsync(string sourcePath, CancellationToken cancellationToken = default) =>
        ImportAsync(sourcePath, _binaries.ImportCoreExecutableAsync, cancellationToken);

    public Task ImportCliExecutableAsync(string sourcePath, CancellationToken cancellationToken = default) =>
        ImportAsync(sourcePath, _binaries.ImportCliExecutableAsync, cancellationToken);

    private async Task ImportAsync(string source, Func<string, CancellationToken, Task> import, CancellationToken token)
    {
        string directory = EasyTierNetworkHost.EnsureHostDirectory();
        using var control = await BackgroundHostFiles.AcquireControlAsync(directory, token);
        using var host = Host(Snapshot(directory));
        if (host != null) throw new InvalidOperationException(ServiceMessages.Get("EasyTierStopEasyTierBeforeImportingAnExecutable"));
        await import(source, token);
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        var settings = preferences.Load();
        string directory = EasyTierNetworkHost.EnsureHostDirectory();
        using var control = await BackgroundHostFiles.AcquireControlAsync(directory, cancellationToken);
        var state = Snapshot(directory);
        using var existing = Host(state);
        if (existing != null)
            await WaitForRoomAsync(existing, directory, cancellationToken);
        else
        {
            using (BackgroundHostFiles.AcquireHost(directory)) { }
            await StopOrphanCoreAsync(state);
            File.Delete(EasyTierNetworkHost.StopFile(directory));
            File.Delete(EasyTierNetworkHost.StateFile(directory));
            using var staged = await Task.Run(() => ServerHostRuntimeStager.Prepare(ServerHostRuntimeStager.ResolveExecutablePath(),
                cancellationToken: cancellationToken), cancellationToken);
            var info = new ProcessStartInfo(staged.ExecutablePath)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
                WorkingDirectory = Path.GetDirectoryName(staged.ExecutablePath)!,
                ArgumentList = { "--easytier", settings.WorkspaceRoot }
            };
            using var child = Process.Start(BackgroundProcessLauncher.Prepare(info)) ?? throw new IOException("Could not start the EasyTier host.");
            try
            {
                await child.StandardInput.WriteLineAsync(JsonSerializer.Serialize(settings.EasyTier));
                child.StandardInput.Close();
                await WaitForRoomAsync(child, directory, cancellationToken);
            }
            catch
            {
                await TerminateAsync(child);
                await StopOrphanCoreAsync(Snapshot(directory));
                throw;
            }
        }
        var lifetime = _lifetime.Token;
        lock (_monitorGate)
            if (_monitor == null || _monitor.IsCompleted) _monitor = Task.Run(() => MonitorAsync(lifetime));
    }

    public async Task StopAsync(TimeSpan gracefulTimeout, CancellationToken cancellationToken = default)
    {
        string directory = EasyTierNetworkHost.EnsureHostDirectory();
        using var control = await BackgroundHostFiles.AcquireControlAsync(directory, cancellationToken);
        var state = Snapshot(directory);
        using var host = Host(state);
        if (host != null)
        {
            await File.WriteAllTextAsync(EasyTierNetworkHost.StopFile(directory), "stop", cancellationToken);
            try { await host.WaitForExitAsync(cancellationToken).WaitAsync(gracefulTimeout, cancellationToken); }
            catch (TimeoutException) { await TerminateAsync(host); }
        }
        await StopOrphanCoreAsync(state);
        StatusChanged?.Invoke(this, GetCurrentStatus());
    }

    private async Task StopOrphanCoreAsync(EasyTierHostSnapshot? state)
    {
        if (state?.Core is not { } identity || identity.ExecutablePath != CoreExecutablePath) return;
        using var core = BackgroundHostFiles.ResolveProcess(identity);
        if (core != null) await TerminateAsync(core);
    }

    private static async Task TerminateAsync(Process process)
    {
        if (process.HasExited) return;
        try { process.Kill(entireProcessTree: true); }
        catch (InvalidOperationException) when (process.HasExited) { return; }
        await process.WaitForExitAsync();
    }

    private static async Task WaitForRoomAsync(Process host, string directory, CancellationToken token)
    {
        var deadline = Stopwatch.StartNew();
        while (true)
        {
            var state = Snapshot(directory);
            if (host.HasExited)
                throw new IOException(state?.Room.LastError is { Length: > 0 } error ? error : "EasyTier host exited before it was ready.");
            if (state?.Host.ProcessId == host.Id && state.Room.IsReady) return;
            if (deadline.Elapsed >= TimeSpan.FromSeconds(65)) throw new TimeoutException("Timed out waiting for the EasyTier room.");
            await Task.Delay(100, token);
        }
    }

    private async Task MonitorAsync(CancellationToken token)
    {
        string? previous = null;
        while (!token.IsCancellationRequested)
        {
            var status = GetCurrentStatus();
            string current = JsonSerializer.Serialize(status);
            if (current != previous) StatusChanged?.Invoke(this, status);
            previous = current;
            if (!status.IsRunning) return;
            await Task.Delay(1000, token).ConfigureAwait(false);
        }
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }
}
