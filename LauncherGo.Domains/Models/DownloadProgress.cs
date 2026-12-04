namespace LauncherGo.Domains.Models;

public readonly record struct DownloadProgress(long BytesReceived, long? TotalBytes, bool IsPreparing = false)
{
    public static DownloadProgress Preparing => new(0, null, true);
}
