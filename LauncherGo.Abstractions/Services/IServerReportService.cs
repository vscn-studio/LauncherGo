using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

public interface IServerReportService
{
    IReadOnlyList<ServerReportFile> ListReports(InstanceProfile profile);
    Task<ServerPerformanceReport> ReadAsync(string path, CancellationToken cancellationToken = default);
    Task<ServerReportFile> CaptureAsync(InstanceProfile profile, int? profilerSeconds = null, CancellationToken cancellationToken = default);
}
