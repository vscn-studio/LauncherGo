namespace LauncherGo.QQBot.Configuration;

/// <summary>
///     VS2QQ 机器人配置
/// </summary>
public sealed record RobotSettings
{
    public bool Enabled { get; set; } = true;
    public bool AutoStart { get; set; }
    public bool EnableNativeMarkdown { get; set; }
    public RobotAiSettings Ai { get; set; } = new();
    public RobotModDbNewsSettings ModDbNews { get; set; } = new();
    public RobotAiEmbeddingsSettings AiEmbeddings { get; set; } = new();
    public RobotWebhookSettings Webhook { get; set; } = new();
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

    /// <summary>Share ordinary chat across all groups and servers in this connection's instance links.</summary>
    public bool RelayAcrossAllLinks { get; set; }

    /// <summary>Whether player lifecycle events (join, leave, death) are relayed to QQ groups.</summary>
    public bool RelayPlayerEvents { get; set; } = true;

    /// <summary>Whether server notification events are relayed to QQ groups.</summary>
    public bool RelayServerNotifications { get; set; } = true;

    public bool SendModArchiveOnServerStart { get; set; }

    public bool EnablePlayerBinding { get; set; } = true;

    public int ReconnectIntervalSec { get; set; } = 5;

    public string DatabasePath { get; set; } = string.Empty;

    public string DefaultEncoding { get; set; } = "utf-8";

    public string FallbackEncoding { get; set; } = "gbk";

    public IReadOnlyList<long> SuperUsers { get; set; } = [];

}

public sealed record RobotAiEmbeddingsSettings
{
    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = "";
    public string Model { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public int BatchSize { get; set; } = 20;
    public int RefreshHours { get; set; } = 24;
    public int SearchResultCount { get; set; } = 5;
    public string DatabasePath { get; set; } = "";
}

public sealed record RobotWebhookSettings
{
    public bool Enabled { get; set; }
    public string ListenAddress { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 18765;
    public long GroupId { get; set; }
    public string Secret { get; set; } = "";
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

public sealed record RobotModDbNewsSettings
{
    public const string DefaultAiPrompt = "优先推送有明确玩法或实用功能的模组，排除纯测试、已废弃和重复内容。同一作者每批最多选择一个模组。只根据 ModDB 提供的信息编写中文简介。";

    public bool Enabled { get; set; }
    public long GroupId { get; set; }
    public string PublishTime { get; set; } = "09:00";
    public bool IntervalEnabled { get; set; }
    public int IntervalMinutes { get; set; } = 60;
    public int IntervalCount { get; set; } = 2;
    public string WindowStart { get; set; } = "09:00";
    public string WindowEnd { get; set; } = "22:00";
    public bool UseAi { get; set; }
    public string AiPrompt { get; set; } = DefaultAiPrompt;
}
