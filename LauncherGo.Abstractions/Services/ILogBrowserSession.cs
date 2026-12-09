using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

// Entries at or after ReplaceFrom in this file are superseded by Entries.
public sealed record LogFileChange(string FilePath, long ReplaceFrom, IReadOnlyList<LogEntry> Entries);
public sealed record LogReadResult(IReadOnlyList<LogFileChange> Changes, bool HasEarlier, IReadOnlyList<string> Errors);

public interface ILogBrowserSession
{
    void FollowLatest() { }
    LogReadResult Read(IReadOnlyList<InstanceProfile> profiles, bool loadEarlier, CancellationToken cancellationToken);
    LogReadResult ReadInstance(InstanceProfile profile, bool loadEarlier, CancellationToken cancellationToken) =>
        Read([profile], loadEarlier, cancellationToken);
}
