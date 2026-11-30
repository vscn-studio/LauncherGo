namespace LauncherGo.Domains.Models;

public enum LogSeverity { Unknown, Trace, Debug, Information, Warning, Error, Fatal }

public sealed record LogEntry(
    DateTime? Timestamp, LogSeverity Level, string Source, string? Category, string? Object,
    string? EventId, string Message, string? Exception, string RawMessage, string FilePath, long Offset);
