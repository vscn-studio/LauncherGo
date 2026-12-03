namespace LauncherGo.QQBot.Configuration;

internal sealed class BotSettings
{
    public string WebSocketUrl { get; set; } = "ws://127.0.0.1:3001/";
    public string AccessToken { get; set; } = string.Empty;
    public List<long> GroupIds { get; set; } = [];
    public List<long> AdminIds { get; set; } = [];
    public List<BindingSetting> Bindings { get; set; } = [];
    public int ReconnectIntervalSeconds { get; set; } = 5;
    public bool AutoStart { get; set; }
    public bool RelayGroupChatToServer { get; set; } = true;
    public bool RelayServerEvents { get; set; } = true;
}

internal sealed class BindingSetting
{
    public string ProfileId { get; set; } = string.Empty;
    public long GroupId { get; set; }
}
