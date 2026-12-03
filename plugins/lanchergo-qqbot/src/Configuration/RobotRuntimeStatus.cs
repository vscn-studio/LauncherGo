namespace LauncherGo.QQBot.Configuration;

/// <summary>
///     机器人运行状态
/// </summary>
public sealed record RobotRuntimeStatus
{
    public bool IsRunning { get; set; }

    public bool IsConnected { get; set; }

    public int? ProcessId { get; set; }

    public DateTimeOffset? StartedAtUtc { get; set; }

    public string? OneBotWsUrl { get; set; }
}
