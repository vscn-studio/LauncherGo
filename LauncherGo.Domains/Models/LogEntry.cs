namespace LauncherGo.Domains.Models;

public enum LogSeverity { Unknown, Trace, Debug, Information, Warning, Error, Fatal }

public static class LogSeverityParser
{
    public static LogSeverity FromLabel(string? level) => level?.ToUpperInvariant() switch
    {
        "VRB" or "TRACE" or "VERBOSE" or "VERBOSEDEBUG" => LogSeverity.Trace,
        "DBG" or "DEBUG" => LogSeverity.Debug,
        "INF" or "INFO" or "INFORMATION" or "NOTIFICATION" or "EVENT" or "AUDIT" or "BUILD" or "CHAT" or "WORLDGEN" or "STORYEVENT" => LogSeverity.Information,
        "WRN" or "WARN" or "WARNING" => LogSeverity.Warning,
        "ERR" or "ERROR" => LogSeverity.Error,
        "FTL" or "FATAL" or "CRITICAL" => LogSeverity.Fatal,
        _ => LogSeverity.Unknown
    };
}

public sealed record LogEntry(
    DateTime? Timestamp, LogSeverity Level, string Source, string? Category, string? Object,
    string? EventId, string Message, string? Exception, string RawMessage, string FilePath, long Offset)
{
    public string? InstanceId { get; init; }
}
