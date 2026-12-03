namespace LauncherGo.ServerMap.Configuration;

internal sealed class MapSettingsStore
{
    public Dictionary<string, MapSettings> Profiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool AutoStart { get; set; }
    public MapSettings ForProfile(string id) => Profiles.TryGetValue(id, out var settings) ? settings : new MapSettings { AutoStart = AutoStart };
}

internal sealed class MapSettings
{
    public bool Enabled { get; set; } = true;
    public string ListenAddress { get; set; } = "127.0.0.1";
    public int ListenPort { get; set; } = 5081;
    public string PublicUrl { get; set; } = string.Empty;
    public bool AutoStart { get; set; }
    public int RefreshSeconds { get; set; } = 10;

    public string GetUrl() => string.IsNullOrWhiteSpace(PublicUrl) ? $"http://{ListenAddress}:{ListenPort}/" : PublicUrl.TrimEnd('/') + "/";
}
