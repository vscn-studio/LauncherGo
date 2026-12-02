namespace LauncherGo.Domains.Models;

public sealed record FrpProfile
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; init; } = "";
    public string ExecutablePath { get; init; } = OperatingSystem.IsWindows() ? "frpc.exe" : "frpc";
    public string ConfigPath { get; init; } = "";
    public string Arguments { get; init; } = "-c \"{config}\"";
    public string WorkingDirectory { get; init; } = "";
    public bool AutoStart { get; init; }
}
