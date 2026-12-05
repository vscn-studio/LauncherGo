namespace LauncherGo.Domains.Models;

public sealed record RemoteAgentSettings(bool Enabled = false, string ListenAddress = "0.0.0.0", int Port = 18766,
    bool AllowManagement = true, bool AllowHosting = false);
public sealed record RemoteConnection(Guid Id, string Name, string Endpoint, string PairingKey)
{
    public override string ToString() => Name;
}
public sealed record RemoteInstance(string Id, string Name, string Version, bool Running, int Players, double CpuPercent, long MemoryBytes);
public sealed record RemoteHostInfo(int Protocol, string Name, bool AllowManagement, string[] Versions, RemoteInstance[] Instances,
    bool AllowHosting = false, bool SupportsHosting = false, string Platform = "");
public sealed record RemoteInstanceAction(string Action, string? Command = null);
public sealed record RemoteInstanceCreation(string Name, string Version);
