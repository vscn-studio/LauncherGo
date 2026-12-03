namespace LauncherGo.ServerMap.Configuration;

public sealed class ServerMapSettings
{
    public bool AutoStart { get; set; }
    public int RefreshSeconds { get; set; } = 10;
    public bool Enabled { get; set; } = true;
    public string ListenAddress { get; set; } = "127.0.0.1";
    public int ListenPort { get; set; } = 5081;
    public bool UseHttps { get; set; }
    public string CertificatePath { get; set; } = string.Empty;
    public string PrivateKeyPath { get; set; } = string.Empty;
    public string WebRoot { get; set; } = string.Empty;
    public int BackendPort { get; set; } = 5080;
    public string BackendToken { get; set; } = string.Empty;
    public string PublicUrl { get; set; } = string.Empty;
}

public sealed class ServerMapRuntimeStatus
{
    public string ProfileId { get; set; } = string.Empty;
    public bool IsRunning { get; set; }
    public int ProcessId { get; set; }
    public string Error { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

public sealed class ServerMapRenderProgress
{
    public int CacheProtocol { get; set; }
    public string Phase { get; set; } = "";
    public string Reason { get; set; } = "";
    public bool Rebuilding { get; set; }
    public string RebuildId { get; set; } = "";
    public long Pending { get; set; }
    public long Completed { get; set; }
    public long Failed { get; set; }
    public long SurfaceExtraction { get; set; }
    public long Coloring { get; set; }
    public long Parents { get; set; }
    public long Indexing { get; set; }
    public long AwaitingSave { get; set; }
    public long DeferredGeneration { get; set; }
    public long TranslocatorCount { get; set; }
    public string? Error { get; set; }
}
