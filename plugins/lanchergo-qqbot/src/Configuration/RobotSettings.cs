namespace LauncherGo.QQBot.Configuration;

/// <summary>
///     VS2QQ 机器人配置
/// </summary>
public sealed record RobotSettings
{
    public bool Enabled { get; set; } = true;
    public bool AutoStart { get; set; }
    public RobotAiSettings Ai { get; set; } = new();
    public string OneBotWsUrl { get; set; } = "ws://127.0.0.1:3001/";

    public string? AccessToken { get; set; }

    public IReadOnlyList<long> BoundGroupIds { get; set; } = [];

    public IReadOnlyList<RobotProfileBinding> ProfileBindings { get; set; } = [];

    public IReadOnlyList<RobotCustomCommand> CustomCommands { get; set; } = [];

    public IReadOnlyList<RobotTeleportPoint> TeleportPoints { get; set; } = [];

    /// <summary>Whether game chat events are relayed from the server to QQ groups.</summary>
    public bool RelayChatMessages { get; set; } = true;

    /// <summary>Whether non-command QQ group messages are relayed to the game server.</summary>
    public bool RelayGroupChatToServer { get; set; } = true;

    /// <summary>Whether player lifecycle events (join, leave, death) are relayed to QQ groups.</summary>
    public bool RelayPlayerEvents { get; set; } = true;

    /// <summary>Whether server notification events are relayed to QQ groups.</summary>
    public bool RelayServerNotifications { get; set; } = true;

    public bool EnablePlayerBinding { get; set; } = true;

    public int ReconnectIntervalSec { get; set; } = 5;

    public string DatabasePath { get; set; } = string.Empty;

    public string DefaultEncoding { get; set; } = "utf-8";

    public string FallbackEncoding { get; set; } = "gbk";

    public IReadOnlyList<long> SuperUsers { get; set; } = [];

}

public sealed record RobotAiSettings
{
    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = "";
    public string Model { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public string Instructions { get; set; } = "";
    public bool UseMcp { get; set; }
}
