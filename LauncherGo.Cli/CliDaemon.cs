using LauncherGo.Abstractions.Services;
using LauncherGo.PluginSdk;
using LauncherGo.PluginSdk.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace LauncherGo.Cli;

internal sealed class CliDaemon(IServiceProvider services, string workspace)
{
    private LauncherRestartState? _previous;
    private bool _ready;

    private T Get<T>() where T : notnull => services.GetRequiredService<T>();

    public async Task StartAsync(CancellationToken token)
    {
        var prefs = Get<ILauncherPreferencesService>().Load();
        try { _previous = LauncherRestartState.Take(workspace); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException)
        {
            Console.Error.WriteLine($"Could not read restart state: {ex.Message}");
        }
        async Task Start(string name, Func<Task> action)
        {
            token.ThrowIfCancellationRequested();
            try { await action(); }
            catch (Exception ex) when (!token.IsCancellationRequested) { Console.Error.WriteLine($"{name}: {ex.Message}"); }
        }
        await Start("Instance hooks", () => Get<IInstanceHookService>().OpenWorkspaceAsync(workspace));
        await Start("LauncherGo Agent", () => Get<IRemoteControlService>().ResumeAsync(workspace, token));
        if (_previous?.Mcp ?? prefs.Mcp.StartOnLaunch)
            await Start("MCP", () => CliCommands.StartMcpAsync(services, token));
        var extensions = Get<IExtensionManager>();
        await Start("Extensions", () => _previous == null
            ? extensions.InitializeAsync(token) : extensions.ResumeAfterRestartAsync(_previous.Extensions, token));
        var tunnels = Get<IFrpService>();
        await Start("FRP", async () =>
        {
            foreach (var profile in LauncherRestartState.ProfilesToStart(tunnels.GetProfiles(), _previous))
                await Start(profile.Name, async () =>
                {
                    if (!tunnels.GetCurrentStatus(profile.Id).IsRunning) await tunnels.StartAsync(profile.Id, token);
                });
        });
        if (_previous?.EasyTier ?? prefs.AutoStartEasyTierOnLaunch)
            await Start("EasyTier", async () =>
            {
                var room = Get<IEasyTierService>();
                if (!room.GetCurrentStatus().IsRunning) await room.StartAsync(token);
            });
        // Automation refreshes instance controllers, loads schedules and starts its timer on construction.
        Get<IAutomationService>();
        if (prefs.AutoStartServerOnLaunch)
        {
            var servers = Get<IServerProcessService>();
            foreach (var profile in Get<IInstanceProfileService>().GetProfiles().Where(p => prefs.AutoStartServerProfileIds.Contains(p.Id)))
                await Start(profile.Name, async () =>
                {
                    if (!(await servers.RefreshStatusAsync(profile.Id, token)).IsRunning) await servers.StartAsync(profile, token);
                });
        }
        _ready = true;
    }

    public async Task DetachAsync()
    {
        await Get<IRemoteControlService>().StopAsync();
        if (!_ready)
        {
            if (_previous != null) await _previous.SaveAsync(workspace);
            return;
        }
        var frp = Get<IFrpService>();
        var mcp = Get<IMcpService>();
        var state = LauncherRestartState.Capture(frp, frp.GetProfiles().Select(p => p.Id),
            Get<IEasyTierService>().GetCurrentStatus().IsRunning, mcp.IsRunning);
        await Get<IExtensionManager>().PrepareForRestartAsync(connections => (state with { Extensions = connections }).SaveAsync(workspace));
        await mcp.StopAsync();
    }
}
