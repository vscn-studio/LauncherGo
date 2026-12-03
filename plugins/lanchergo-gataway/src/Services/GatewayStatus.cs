namespace LauncherGo.Gateway.Services;

internal sealed record GatewayStatus(string? ListenEndpoint, int ActiveConnections, long Accepted, long Rejected,
    long Failed, long ClientBytes, long BackendBytes);

internal sealed record RouteEntry(DateTimeOffset OccurredAt, string Client, string Backend, string Action, string Details);
