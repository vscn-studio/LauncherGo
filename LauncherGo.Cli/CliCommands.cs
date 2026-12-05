using System.Security.Cryptography;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.PluginSdk.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace LauncherGo.Cli;

internal sealed class CliCommands(IServiceProvider services, string workspace, bool serving)
{
    private T Get<T>() where T : notnull => services.GetRequiredService<T>();
    private IInstanceProfileService Profiles => Get<IInstanceProfileService>();
    private IServerProcessService Servers => Get<IServerProcessService>();
    private static bool Matches(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    private static string Lines(IEnumerable<string> rows) => string.Join(Environment.NewLine, rows);

    private InstanceProfile Profile(string query)
    {
        var profiles = Profiles.GetProfiles();
        return profiles.FirstOrDefault(p => Matches(p.Id, query)) ??
            (profiles.Where(p => Matches(p.Name, query)).ToArray() switch
            {
                [var single] => single,
                [] => throw new ArgumentException($"Unknown instance: {query}"),
                _ => throw new ArgumentException($"More than one instance is named {query}. Use the instance ID.")
            });
    }

    public async Task<CliReply> ExecuteAsync(CliRequest request, CancellationToken token)
    {
        try
        {
            var a = request.Args;
            string PathFromCaller(string path) => Path.GetFullPath(path, request.Directory);
            string text;
            switch (a)
            {
                case ["service", "status"]:
                    return new(serving ? 0 : 3, $"{(serving ? "running" : "inactive")}\t{workspace}");
                case ["service", "reload"]:
                    RequireService();
                    await Get<IAutomationService>().ReloadAsync(token);
                    text = "Schedules reloaded.";
                    break;
                case ["package", "list"]:
                    text = Lines(Profiles.GetInstalledVersions()); break;
                case ["package", "import", var archive]:
                    text = await Get<IServerPackageService>().ImportServerPackageAsync(PathFromCaller(archive), Get<ILauncherPreferencesService>().Load().ServerDirectory, token);
                    break;
                case ["instance", "list"]:
                    text = Lines(Profiles.GetProfiles().Select(p => $"{p.Id}\t{p.Name}\t{p.Version}")); break;
                case ["instance", "create", var name, var version, .. var directory] when directory.Length <= 1:
                    var created = await Profiles.CreateProfileAsync(name, version, directory.Length == 0 ? "" : PathFromCaller(directory[0]), ServerEngine.Vanilla, "", token);
                    await ReloadSchedules(token);
                    text = $"{created.Id}\t{created.DirectoryPath}"; break;
                case ["instance", "import", var directoryPath, .. var versions] when versions.Length <= 1:
                    var imported = Profiles.ImportProfile(PathFromCaller(directoryPath), ServerEngine.Vanilla, versions.FirstOrDefault() ?? "", "");
                    await ReloadSchedules(token);
                    text = $"{imported.Id}\t{imported.DirectoryPath}"; break;
                case ["instance", "status" or "start" or "stop" or "restart", var id]:
                    text = await ControlInstance(Profile(id), a[1], token); break;
                case ["instance", "autostart", var targetId, "on" or "off"]:
                    var autoProfile = Profile(targetId);
                    var preferences = Get<ILauncherPreferencesService>();
                    var settings = preferences.Load();
                    settings.AutoStartServerProfileIds.RemoveAll(id => Matches(id, autoProfile.Id));
                    if (a[3] == "on") settings.AutoStartServerProfileIds.Add(autoProfile.Id);
                    settings.AutoStartServerOnLaunch = settings.AutoStartServerProfileIds.Count > 0 && (settings.AutoStartServerOnLaunch || a[3] == "on");
                    settings.AutoStartServerProfileId = settings.AutoStartServerProfileIds.FirstOrDefault() ?? "";
                    preferences.Save(settings);
                    text = $"{autoProfile.Name}\tautostart {a[3]}"; break;
                case ["instance", "command", var target, _, ..]:
                    string command = string.Join(' ', a[3..]).Trim();
                    if (command.Length == 0 || command.Any(char.IsControl)) throw new ArgumentException("Provide one console command.");
                    var server = Profile(target);
                    if (!(await Servers.RefreshStatusAsync(server.Id, token)).IsRunning) throw new InvalidOperationException("Instance is stopped.");
                    await Servers.SendCommandAsync(server.Id, command, token);
                    text = "Sent."; break;
                case ["logs", var logTarget, .. var counts] when counts.Length <= 1:
                    int count = counts.Length == 0 ? 50 : int.TryParse(counts[0], out int value) ? value : 0;
                    if (count is < 1 or > 1000) throw new ArgumentException("Log count must be between 1 and 1000.");
                    text = RecentLogs(Profile(logTarget), count, token); break;
                case ["mods", "list", var modTarget]:
                    text = Lines((await Get<IInstanceModService>().GetModsAsync(Profile(modTarget), token))
                        .Select(m => $"{m.ModId}\t{m.Version}\t{(m.IsDisabled ? "disabled" : "enabled")}\t{m.Name}")); break;
                case ["mods", "import", var importTarget, _, ..]:
                    var installed = await Get<IInstanceModService>().ImportModsAsync(Profile(importTarget), a[3..].Select(PathFromCaller).ToArray(), token);
                    if (installed.Count == 0) throw new InvalidDataException("No importable mods in the supplied paths.");
                    text = Lines(installed.Select(m => $"{m.ModId}\t{m.Version}")); break;
                case ["mods", "enable" or "disable", var toggleTarget, var modId, var modVersion]:
                    var profile = Profile(toggleTarget);
                    var mods = Get<IInstanceModService>();
                    if (!(await mods.GetModsAsync(profile, token)).Any(m => Matches(m.ModId, modId) && Matches(m.Version, modVersion)))
                        throw new ArgumentException($"Unknown installed mod: {modId}@{modVersion}");
                    await mods.SetModEnabledAsync(profile, modId, modVersion, a[1] == "enable", token);
                    text = "Mod configuration saved."; break;
                case ["mods", "check" or "update", var updateTarget, var updateId]:
                    text = await CheckMod(Profile(updateTarget), updateId, a[1] == "update", token); break;
                case ["saves", "list", var saveTarget]:
                    text = Lines((await Get<IInstanceSaveService>().GetSavesAsync(Profile(saveTarget), token))
                        .Where(s => s.Exists).Select(s => $"{s.FileName}\t{s.SizeBytes}\t{s.FullPath}")); break;
                case ["backup", var backupTarget]:
                    var backup = Profile(backupTarget);
                    if ((await Servers.RefreshStatusAsync(backup.Id, token)).IsRunning)
                    {
                        string file = $"cli-{Guid.NewGuid():N}.vcdbs";
                        await Servers.SendCommandAsync(backup.Id, "/genbackup " + file, token);
                        text = $"Backup requested: {file}";
                    }
                    else text = await Get<IInstanceSaveService>().BackupActiveSaveAsync(backup, token);
                    break;
                case ["extensions", ..]:
                    RequireService();
                    text = await ExtensionCommand(a, request.Directory, token); break;
                case ["mcp", "status" or "start" or "stop"]:
                    RequireService();
                    var mcp = Get<IMcpService>();
                    if (a[1] == "start") await StartMcpAsync(services, token);
                    if (a[1] == "stop") await mcp.StopAsync(token);
                    text = mcp.IsRunning ? "running" : "stopped"; break;
                case ["agent", _, ..]:
                    RequireService();
                    text = await AgentCommand(a, token); break;
                case ["frp", "list"]:
                    var frp = Get<IFrpService>();
                    text = Lines(frp.GetProfiles().Select(p => $"{p.Id}\t{p.Name}\t{(frp.GetCurrentStatus(p.Id).IsRunning ? "running" : "stopped")}")); break;
                case ["frp", "start" or "stop", var frpId]:
                    var tunnels = Get<IFrpService>();
                    if (!Guid.TryParse(frpId, out var guid) || !tunnels.GetProfiles().Any(p => p.Id == guid)) throw new ArgumentException("Unknown FRP profile ID.");
                    if (a[1] == "start") await tunnels.StartAsync(guid, token); else await tunnels.StopAsync(guid, token);
                    bool running = tunnels.GetCurrentStatus(guid).IsRunning;
                    if (!serving) await LauncherRestartState.UpdatePendingAsync(workspace, s => s with
                    {
                        Frp = running ? s.Frp.Append(guid).Distinct().ToArray() : s.Frp.Where(id => id != guid).ToArray()
                    });
                    text = running ? "running" : "stopped"; break;
                case ["easytier", "status" or "start" or "stop"]:
                    var room = Get<IEasyTierService>();
                    if (a[1] == "start") await room.StartAsync(token);
                    if (a[1] == "stop") await room.StopAsync(TimeSpan.FromSeconds(10), token);
                    bool roomRunning = room.GetCurrentStatus().IsRunning;
                    if (!serving && a[1] != "status")
                        await LauncherRestartState.UpdatePendingAsync(workspace, s => s with { EasyTier = roomRunning });
                    text = roomRunning ? "running" : "stopped"; break;
                default: throw new ArgumentException("Unknown command or incorrect arguments. See launchergo-cli --help.");
            }
            return new(0, text);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception ex) { return new(1, ex.Message); }
    }

    private void RequireService()
    {
        if (!serving) throw new InvalidOperationException("Start launchergo-cli serve or the launchergo-cli systemd unit for this workspace.");
    }

    private async Task<string> AgentCommand(string[] args, CancellationToken token)
    {
        var agent = Get<IRemoteControlService>();
        var settings = agent.Settings(workspace);
        switch (args)
        {
            case ["agent", "key" or "rotate"]: return await agent.PairingKeyAsync(workspace, args[1] == "rotate", token);
            case ["agent", "start", var ip, var port, .. var access] when access is [] or ["readonly"] or ["manage"]:
                if (!int.TryParse(port, out int number)) throw new ArgumentException("Invalid agent port.");
                settings = settings with { ListenAddress = ip, Port = number, AllowManagement = access.Length == 0 ? settings.AllowManagement : access[0] == "manage" };
                await agent.ConfigureAsync(workspace, settings with { Enabled = true }, token); break;
            case ["agent", "start"]:
                await agent.ConfigureAsync(workspace, settings with { Enabled = true }, token); break;
            case ["agent", "stop"]:
                await agent.ConfigureAsync(workspace, settings with { Enabled = false }, token); break;
            case ["agent", "status"]: break;
            default: throw new ArgumentException("Unknown agent command. See --help.");
        }
        return $"{(agent.IsRunning ? "running" : "stopped")}\t{settings.ListenAddress}\t{settings.Port}\t{(settings.AllowManagement ? "manage" : "readonly")}";
    }

    private Task ReloadSchedules(CancellationToken token) => serving ? Get<IAutomationService>().ReloadAsync(token) : Task.CompletedTask;

    private async Task<string> ControlInstance(InstanceProfile p, string action, CancellationToken token)
    {
        var status = await Servers.RefreshStatusAsync(p.Id, token);
        if (action == "status") return $"{p.Id}\t{p.Name}\t{(status.IsRunning ? "running" : "stopped")}\tPID={status.ProcessId}\tplayers={status.OnlinePlayers}\tbytes={status.MemoryBytes}";
        if ((action is "stop" or "restart") && status.IsRunning)
            await Servers.StopAsync(p.Id, TimeSpan.FromSeconds(60), token);
        if (action is "start" or "restart") await Servers.StartAsync(p, token);
        return $"{p.Name}\t{(action == "stop" ? "stopped" : "started")}";
    }

    private async Task<string> CheckMod(InstanceProfile profile, string id, bool install, CancellationToken token)
    {
        var mods = Get<IInstanceModService>();
        var mod = (await mods.GetModsAsync(profile, token)).Where(m => Matches(m.ModId, id)).ToArray() switch
        {
            [var one] => one,
            [] => throw new ArgumentException($"Unknown mod: {id}"),
            _ => throw new ArgumentException($"Multiple installations of {id}. Resolve the duplicates first.")
        };
        var result = await Get<IModUpdateService>().CheckAsync(mod, token);
        if (install && result.IsUpdateAvailable)
        {
            await mods.UpdateModAsync(profile, mod, result.DownloadUrl, token, result.LatestVersion);
            return $"{id}\tinstalled {result.LatestVersion}";
        }
        return $"{id}\tinstalled={mod.Version}\tlatest={result.LatestVersion}";
    }

    private string RecentLogs(InstanceProfile profile, int count, CancellationToken token)
    {
        var session = Get<ILogBrowserSession>();
        var entries = new Dictionary<(string Path, long Offset), LogEntry>();
        bool earlier = false;
        do
        {
            var result = session.ReadInstance(profile, earlier, token);
            if (result.Errors.Count != 0) throw new IOException(Lines(result.Errors));
            foreach (var change in result.Changes)
                foreach (var entry in change.Entries.Where(e => e.InstanceId == profile.Id)) entries[(entry.FilePath, entry.Offset)] = entry;
            earlier = result.HasEarlier;
        } while (earlier && entries.Count < count);
        return Lines(entries.Values.OrderBy(e => e.Timestamp).ThenBy(e => e.FilePath).ThenBy(e => e.Offset).TakeLast(count).Select(e => e.RawMessage));
    }

    private async Task<string> ExtensionCommand(string[] args, string directory, CancellationToken token)
    {
        var extensions = Get<IExtensionManager>();
        switch (args)
        {
            case [_, "list"]: return Lines(extensions.GetInstalled().Select(e => $"{e.Id}\t{e.Version}\t{(e.IsRunning ? "running" : e.Enabled ? "enabled" : "disabled")}\t{e.Error}"));
            case [_, "install", var path]: await extensions.InstallFromDirectoryAsync(Path.GetFullPath(path, directory), token); break;
            case [_, "enable" or "disable", var id]: await extensions.SetEnabledAsync(id, args[1] == "enable", token); break;
            case [_, "restart", var id]: await extensions.RestartAsync(id, token); break;
            default: throw new ArgumentException("See launchergo-cli --help for extension commands.");
        }
        return "Extension configuration applied.";
    }

    internal static Task StartMcpAsync(IServiceProvider provider, CancellationToken token)
    {
        var preferences = provider.GetRequiredService<ILauncherPreferencesService>();
        var prefs = preferences.Load();
        if (string.IsNullOrWhiteSpace(prefs.Mcp.Token))
        {
            prefs.Mcp.Token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            preferences.Save(prefs);
        }
        return provider.GetRequiredService<IMcpService>().StartAsync(prefs.Mcp, token);
    }
}
