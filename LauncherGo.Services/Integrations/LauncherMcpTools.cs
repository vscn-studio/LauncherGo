using System.ComponentModel;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;

namespace LauncherGo.Services;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class LauncherToolAttribute(string name, string chinese) : Attribute
{
    public string Name { get; } = name;
    public string Chinese { get; } = chinese;
    public bool Management { get; set; }
    public bool Destructive { get; set; }
    public bool External { get; set; }
}

internal sealed partial class LauncherMcpTools(IServiceProvider services)
{
    private T Service<T>() where T : notnull => services.GetRequiredService<T>();
    private IInstanceProfileService Profiles => Service<IInstanceProfileService>();
    private IServerProcessService Servers => Service<IServerProcessService>();
    private InstanceProfile Instance(string instanceId) => Profiles.GetProfileById(instanceId) ?? throw new McpException(ServiceMessages.Get("McpToolsUnknownInstanceID"));

    private InstanceProfile StoppedInstance(string instanceId)
    {
        var p = Instance(instanceId);
        if (Servers.GetCurrentStatus(p.Id).IsRunning) throw new McpException(ServiceMessages.Get("McpToolsStopThisInstanceFirst"));
        return p;
    }

    [LauncherTool("list_instances", "列出实例、版本和启停状态"), Description("List registered instances, versions and running states. Use instanceId in other tools.")]
    public object ListInstances() => Profiles.GetProfiles().Select(p => new { instanceId = p.Id, p.Name, p.Version,
        p.DirectoryPath, p.CreatedAtUtc, running = Servers.GetCurrentStatus(p.Id).IsRunning }).ToArray();

    [LauncherTool("instance_status", "查看资源占用、控制状态和在线玩家"), Description("Read runtime, resource use and online player names for one instance.")]
    public object InstanceStatus(string instanceId)
    {
        var p = Instance(instanceId);
        var s = Servers.GetCurrentStatus(p.Id);
        return new { instanceId = p.Id, p.Name, s.IsRunning, s.StartedAtUtc, s.CpuPercent, s.MemoryBytes, s.OnlinePlayers,
            s.OnlinePlayerNames, s.PeakOnlinePlayers, s.ProcessId, s.CanSendCommands, s.ControlMode };
    }

    [LauncherTool("create_instance", "使用本地版本创建实例", Management = true), Description("Create an instance in the launcher workspace using a version returned by list_versions.")]
    public async Task<object> CreateInstance(string name, string version, CancellationToken cancellationToken)
    {
        var installed = Profiles.GetInstalledVersions().FirstOrDefault(v => v.Equals(version, StringComparison.OrdinalIgnoreCase))
            ?? throw new McpException(ServiceMessages.Get("McpToolsUnknownLocalVersionDownloadAServerPackage"));
        var p = await Profiles.CreateProfileAsync(name, installed, "", ServerEngine.Vanilla, "", cancellationToken);
        return new { instanceId = p.Id, p.Name, p.Version };
    }

    [LauncherTool("rename_instance", "重命名实例", Management = true), Description("Change the display name of a registered instance while preserving its ID.")]
    public string RenameInstance(string instanceId, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var p = Instance(instanceId);
        p.Name = name.Trim();
        Profiles.UpdateProfile(p);
        return p.Name;
    }

    [LauncherTool("remove_instance", "从列表移除已停止的实例，保留数据", Management = true, Destructive = true), Description("Unregister a stopped instance. Its data directory and saves are retained.")]
    public int RemoveInstance(string instanceId) => Profiles.DeleteProfiles([StoppedInstance(instanceId).Id], deleteData: false);

    [LauncherTool("start_instance", "启动服务器实例", Management = true), Description("Start a registered server instance.")]
    public Task StartInstance(string instanceId, CancellationToken token) => Servers.StartAsync(Instance(instanceId), token);

    [LauncherTool("stop_instance", "正常停止服务器实例", Management = true, Destructive = true), Description("Gracefully stop an instance, allowing 20 seconds for shutdown.")]
    public Task StopInstance(string instanceId, CancellationToken token) => Servers.StopAsync(Instance(instanceId).Id, TimeSpan.FromSeconds(20), token);

    [LauncherTool("restart_instance", "重启服务器实例", Management = true, Destructive = true), Description("Stop and then start the same instance.")]
    public async Task RestartInstance(string instanceId, CancellationToken token)
    {
        var p = Instance(instanceId);
        if (Servers.GetCurrentStatus(p.Id).IsRunning) await Servers.StopAsync(p.Id, TimeSpan.FromSeconds(20), token);
        await Servers.StartAsync(p, token);
    }

    [LauncherTool("send_server_command", "向实例终端发送游戏服务器指令", Management = true, Destructive = true), Description("Send one Vintage Story console command to a specific running instance.")]
    public Task SendServerCommand(string instanceId, string command, CancellationToken token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command);
        if (command.Any(char.IsControl)) throw new McpException(ServiceMessages.Get("McpToolsProvideASingleConsoleCommand"));
        return Servers.SendCommandAsync(Instance(instanceId).Id, command.Trim(), token);
    }
}
