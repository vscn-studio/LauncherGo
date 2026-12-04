using System.Collections.Concurrent;
using System.IO.Compression;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services;

public sealed class ServerReportService(IServerBridgeService bridge) : IServerReportService
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _captures = new(StringComparer.OrdinalIgnoreCase);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { MaxDepth = 512 };
    private const int MaximumDocumentBytes = 128 * 1024 * 1024;

    public IReadOnlyList<ServerReportFile> ListReports(InstanceProfile profile)
    {
        var logs = WorkspacePathHelper.GetProfileLogsPath(profile.DirectoryPath);
        if (!Directory.Exists(logs)) return [];
        return new DirectoryInfo(logs).EnumerateFiles("lithosprobe-*.json*")
            .Where(file => file.Extension.Equals(".json", StringComparison.OrdinalIgnoreCase) || file.Name.EndsWith(".json.gz", StringComparison.OrdinalIgnoreCase))
            .Select(file => new ServerReportFile(file.FullName, file.LastWriteTimeUtc, file.Length))
            .OrderByDescending(file => file.UpdatedAt).ToArray();
    }

    public async Task<ServerPerformanceReport> ReadAsync(string path, CancellationToken cancellationToken = default)
    {
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.Asynchronous);
        await using var gzip = path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ? new ReportGZipStream(file) : null;
        if (gzip == null && file.Length > MaximumDocumentBytes) throw ReportTooLarge();
        var report = await JsonSerializer.DeserializeAsync<ServerPerformanceReport>((Stream?)gzip ?? file, JsonOptions, cancellationToken).ConfigureAwait(false);
        if (report is not { Schema: 1 or 2, Kind: "lithos-probe", Server: not null, Mods: not null, Windows: not null, Series.Tiers: not null, Census: not null })
            throw new InvalidDataException(ServiceMessages.Get("ServerReportUnsupportedOrIncompleteLithosProbeReport"));
        foreach (var tier in report.Series.Tiers)
        {
            if (tier is not { SpanSeconds: > 0, Times: not null, Values: not null } || tier.Values.Values.Any(values => values == null))
                throw new InvalidDataException(ServiceMessages.Get("ServerReportInvalidReportTimeline"));
            long previous = long.MinValue;
            foreach (long time in tier.Times)
            {
                if (time < previous || time is < -62135596800000 or > 253402300799999)
                    throw new InvalidDataException(ServiceMessages.Get("ServerReportInvalidReportTimestamps"));
                previous = time;
            }
        }
        if (report.Mods.Any(mod => mod?.Id == null) || report.Windows.Any(window => window == null))
            throw new InvalidDataException(ServiceMessages.Get("ServerReportInvalidReportMetadata"));
        if (report.Profile is { } profile)
        {
            if (profile.Threads == null || profile.Mods == null || profile.Modules == null ||
                profile.Threads.Any(thread => thread?.Children == null) || profile.Mods.Any(mod => mod?.Id == null) ||
                profile.Modules.Any(module => module == null)) throw new InvalidDataException(ServiceMessages.Get("ServerReportInvalidProfilerData"));
            // Walk iteratively so malformed imports cannot overflow the reader's stack.
            var nodes = new Stack<PerformanceCallNode>(profile.Threads.SelectMany(thread => thread.Children));
            while (nodes.TryPop(out var node))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (node?.Children == null) throw new InvalidDataException(ServiceMessages.Get("ServerReportInvalidProfilerCallTree"));
                foreach (var child in node.Children) nodes.Push(child);
            }
        }
        return report;
    }

    private static InvalidDataException ReportTooLarge() => new("The report exceeds 128 MiB.");

    private sealed class ReportGZipStream(Stream file) : GZipStream(file, CompressionMode.Decompress, leaveOpen: true)
    {
        private int remaining = MaximumDocumentBytes;

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            int count = await base.ReadAsync(buffer[..Math.Min(buffer.Length, remaining + 1)], cancellationToken).ConfigureAwait(false);
            if (count > remaining) throw ReportTooLarge();
            remaining -= count;
            return count;
        }
    }

    public async Task<ServerReportFile> CaptureAsync(InstanceProfile profile, int? profilerSeconds = null, CancellationToken cancellationToken = default)
    {
        if (profilerSeconds is < 1 or > 300) throw new ArgumentOutOfRangeException(nameof(profilerSeconds));
        var gate = _captures.GetOrAdd(profile.Id, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var settings = await bridge.LoadSettingsAsync(profile, cancellationToken).ConfigureAwait(false);
            if (!settings.IncludePerformanceInfo) throw new InvalidOperationException(ServiceMessages.Get("ServerReportPerformanceCollectionIsDisabledInServerBridge"));
            var runtime = await bridge.GetRuntimeStatusAsync(profile, cancellationToken).ConfigureAwait(false);
            if (!runtime.IsReady) throw new InvalidOperationException(ServiceMessages.Get("ServerReportStartTheServerAndConnectServerBridge"));
            var before = ListReports(profile).ToDictionary(file => file.Path, file => (file.UpdatedAt, file.Size), StringComparer.OrdinalIgnoreCase);
            await bridge.ExecuteCommandAsync(profile, profilerSeconds is { } seconds ? $"/probe profiler {seconds}" : "/probe export", cancellationToken).ConfigureAwait(false);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds((profilerSeconds ?? 0) + 45));
            try
            {
                while (true)
                {
                    timeout.Token.ThrowIfCancellationRequested();
                    foreach (var file in ListReports(profile).Where(file => !before.TryGetValue(file.Path, out var old) || old != (file.UpdatedAt, file.Size)))
                    {
                        try
                        {
                            var report = await ReadAsync(file.Path, timeout.Token).ConfigureAwait(false);
                            if ((report.Profile != null) == profilerSeconds.HasValue) return file;
                        }
                        catch (Exception ex) when (ex is IOException or JsonException or InvalidDataException) { }
                    }
                    await Task.Delay(350, timeout.Token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException(ServiceMessages.Get("ServerReportNoCompletedReportWasReceivedCheckThe"));
            }
        }
        finally { gate.Release(); }
    }
}
