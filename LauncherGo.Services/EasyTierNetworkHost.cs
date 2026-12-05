using System.Diagnostics;
using System.Text.Json;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk.Hosting;
using Microsoft.Extensions.Logging;

namespace LauncherGo.Services;

internal sealed record EasyTierHostSnapshot(BackgroundHostState Host, EasyTierRuntimeStatus Room, BackgroundHostState? Core);

public static class EasyTierNetworkHost
{
    internal static string DirectoryPath => Path.Combine(WorkspacePathHelper.EasyTierRoot, "host");
    internal static string StateFile(string directory) => Path.Combine(directory, "room.json");
    internal static string StopFile(string directory) => Path.Combine(directory, "room.stop");

    internal static string EnsureHostDirectory()
    {
        string directory = DirectoryPath;
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(directory);
        else Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        return directory;
    }

    public static async Task<int> RunAsync(string workspace, ILogger<EasyTierService> logger)
    {
        using var runtimeLease = ServerHostRuntimeStager.AcquireCurrentLease();
        WorkspacePathHelper.SetWorkspaceRoot(workspace);
        string directory = EnsureHostDirectory();
        using var hostLock = BackgroundHostFiles.AcquireHost(directory);
        var settings = JsonSerializer.Deserialize<EasyTierIntegrationSettings>(await Console.In.ReadLineAsync() ?? "")
            ?? throw new InvalidDataException("Missing EasyTier room settings.");
        using var self = Process.GetCurrentProcess();
        var identity = BackgroundHostFiles.CaptureProcess(self, self.MainModule!.FileName);
        var room = new EasyTierService(logger, settings);
        BackgroundHostState? coreState = null;
        using var stopping = new CancellationTokenSource();
        var start = room.StartAsync(stopping.Token);
        string? published = null;
        try
        {
            while (!File.Exists(StopFile(directory)))
            {
                bool started = start.IsCompleted;
                if (started) await start.ConfigureAwait(false);
                var status = room.GetCurrentStatus();
                if (started && !status.IsRunning) break;
                if (coreState == null && status.ProcessId is { } pid)
                {
                    using var core = Process.GetProcessById(pid);
                    coreState = BackgroundHostFiles.CaptureProcess(core, room.CoreExecutablePath);
                }
                var json = JsonSerializer.Serialize(status);
                if (published != json)
                {
                    await BackgroundHostFiles.WriteAsync(StateFile(directory), new EasyTierHostSnapshot(identity, status, coreState));
                    published = json;
                }
                await Task.Delay(200);
            }
            return 0;
        }
        finally
        {
            stopping.Cancel();
            try { await start; }
            catch (Exception) when (start.IsCanceled || start.IsFaulted) { }
            var last = room.GetCurrentStatus();
            await room.StopAsync(TimeSpan.FromSeconds(5));
            await BackgroundHostFiles.WriteAsync(StateFile(directory), new EasyTierHostSnapshot(identity,
                new EasyTierRuntimeStatus { ExecutablePath = room.CoreExecutablePath, LastError = last.LastError }, null));
        }
    }
}
