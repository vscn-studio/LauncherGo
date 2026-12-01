using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

public interface IAutomationHistory
{
    void Record(InstanceProfile profile, string message, LogSeverity level = LogSeverity.Information);
    IReadOnlyList<LogEntry> Read(InstanceProfile profile);
    DateTime? LastExecution(InstanceProfile profile);
}

public sealed record ReviewedPlayer(string? Uid, string Name, DateTime? Created, DateTime? Updated,
    TimeSpan GameTime, int Attempts, int Joins, bool Banned, IReadOnlyList<InstanceProfile> Instances,
    IReadOnlyList<string> Names);

public interface IPlayerReviewService
{
    IReadOnlyList<ReviewedPlayer> Read(IReadOnlyList<InstanceProfile> profiles, CancellationToken token);
    IReadOnlyList<LogEntry> ReadLogs(ReviewedPlayer player, CancellationToken token);
    Task SetBannedAsync(ReviewedPlayer player, bool banned);
    Task DeleteAsync(ReviewedPlayer player, IReadOnlyList<InstanceProfile> profiles);
}
