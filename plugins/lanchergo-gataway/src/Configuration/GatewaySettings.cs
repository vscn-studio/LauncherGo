namespace LauncherGo.Gateway.Configuration;

internal sealed class GatewaySettings
{
    public bool AutoStart { get; set; }
    public string ListenAddress { get; set; } = "0.0.0.0";
    public int ListenPort { get; set; } = 42421;
    public int MaxConnections { get; set; } = 200;
    public int MaxConnectionsPerIp { get; set; } = 4;
    public int ConnectTimeoutSeconds { get; set; } = 8;
    public int HealthCheckIntervalSeconds { get; set; } = 5;
    public string AllowListText { get; set; } = string.Empty;
    public string BlockListText { get; set; } = string.Empty;
    public List<BackendSetting> Backends { get; set; } = [];

    public void Validate()
    {
        if (ListenPort is < 1 or > 65535) throw new InvalidOperationException("网关监听端口必须在 1 到 65535 之间。");
        if (Backends.Count == 0) throw new InvalidOperationException("至少配置一个网关后端。");
        if (MaxConnections < 1 || MaxConnectionsPerIp < 1) throw new InvalidOperationException("连接限制必须大于 0。");
        foreach (var backend in Backends)
            if (string.IsNullOrWhiteSpace(backend.Host) || backend.Port is < 1 or > 65535) throw new InvalidOperationException($"后端 {backend.Name} 的地址或端口无效。");
    }

    public static GatewaySettings Default() => new() { Backends = [new BackendSetting { Name = "默认服务器", Host = "127.0.0.1", Port = 42420 }] };
}

internal sealed class BackendSetting
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "服务器";
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 42420;
    public int Weight { get; set; } = 1;
    public string State { get; set; } = "Online";
    public string ProfileId { get; set; } = string.Empty;
}
