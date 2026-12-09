using System.Text.Json.Serialization;

namespace LauncherGo.Domains.Models;

public sealed class McpSettings
{
    public int Port { get; set; } = 18765;
    public string Token { get; set; } = "";
    public bool StartOnLaunch { get; set; }
    public bool AllowManagement { get; set; }

    [JsonIgnore]
    public string Endpoint => $"http://127.0.0.1:{Port}/mcp";
}

public sealed record McpToolInfo(string Name, string Description, string DescriptionZh, bool ReadOnly, bool Destructive);

public enum PushChannel { Webhook, Smtp }

[Flags]
public enum InstanceEventKind { None = 0, ServerStarted = 1, ServerStopped = 2, PlayerJoined = 4, PlayerLeft = 8 }

public sealed record InstanceHookEvent(string Id, string Title, string TitleZh)
{
    public bool FromServerBridge { get; init; }
}

public enum InstanceHookField { Player, Message, Event, InstanceId, InstanceName }

public enum InstanceHookComparison { Equals, NotEquals, Contains, StartsWith, EndsWith }

public sealed record InstanceHookCondition
{
    public InstanceHookField Field { get; init; }
    public InstanceHookComparison Comparison { get; init; }
    public string Value { get; init; } = "";
    public bool IgnoreCase { get; init; } = true;
}

public sealed record InstanceHook
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; init; } = "";
    public bool Enabled { get; init; } = true;
    public PushChannel Channel { get; init; }
    public string ProfileId { get; init; } = "";
    public InstanceEventKind Events { get; init; } = InstanceEventKind.ServerStarted | InstanceEventKind.ServerStopped;
    public IReadOnlyList<string> AdditionalEvents { get; init; } = [];
    public IReadOnlyList<InstanceHookCondition> Conditions { get; init; } = [];
    public string Url { get; init; } = "";
    public string Method { get; init; } = "POST";
    public string BearerToken { get; init; } = "";
    public string MailHost { get; init; } = "";
    public int MailPort { get; init; } = 587;
    public bool StartTls { get; init; } = true;
    public string Username { get; init; } = "";
    public string Password { get; init; } = "";
    public string From { get; init; } = "";
    public string To { get; init; } = "";
    public string Subject { get; init; } = "";
}

public sealed record InstancePushEvent(string Event, string InstanceId, string InstanceName, DateTimeOffset Timestamp,
    string? Player = null, string? Message = null);
