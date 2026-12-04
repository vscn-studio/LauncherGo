using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using LauncherGo.Ui.Views;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ServerReportTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("launchergo-report-tests-");
    private readonly ServerReportService _reader = new(new ServerBridgeService(new InstanceServerConfigService()));
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReadsHealthAndProfileWithSparseMetrics(bool compressed)
    {
        var report = new ServerPerformanceReport
        {
            Schema = 2, Kind = "lithos-probe", GeneratedAt = DateTimeOffset.UtcNow,
            Mods = [new() { Id = "serverbridge", Version = "3.0.0" }],
            Census = new() { ["players"] = 2 },
            Series = new() { Tiers =
            [
                new() { SpanSeconds = 10, Times = [1000, 2000], Values = new() { ["tps"] = [30, 29] } },
                new() { SpanSeconds = 1, Times = [1000, 2000], Values = new() { ["tps"] = [30, 28], ["msptP95"] = [null] } }
            ] },
            Profile = new() { Threads = [new() { Name = "main", Children = [new() { Name = "Tick", Total = 4, Self = 3 }] }] }
        };
        var path = Path.Combine(_root.FullName, "report.json" + (compressed ? ".gz" : ""));
        await WriteReport(path, report);
        var loaded = await _reader.ReadAsync(path);
        Assert.Equal("3.0.0", loaded.BridgeVersion);
        Assert.Equal(28, loaded.Latest("tps"));
        Assert.Equal(2, loaded.Latest("players"));
        Assert.Null(loaded.Latest("msptP95"));
        Assert.Null(loaded.Series.Tiers[1].Value("tps", -1));
        Assert.Null(loaded.Series.Tiers[1].Value("absent", 0));
        Assert.Equal("Tick", Assert.Single(Assert.Single(loaded.Profile!.Threads).Children).Name);
    }

    [Theory]
    [InlineData("\"schema\":9")]
    [InlineData("\"series\":null")]
    [InlineData("\"series\":{\"tiers\":[null]}")]
    [InlineData("\"series\":{\"tiers\":[{\"spanSeconds\":1,\"times\":[2,1]}]}")]
    [InlineData("\"series\":{\"tiers\":[{\"spanSeconds\":1,\"times\":[253402300800000]}]}")]
    [InlineData("\"profile\":{\"threads\":[{\"children\":[null]}]}")]
    [InlineData("\"profile\":{\"mods\":[null]}")]
    [InlineData("\"profile\":{\"modules\":[null]}")]
    public async Task RejectsInvalidImportsBeforeRendering(string invalid)
    {
        var path = Path.Combine(_root.FullName, "invalid.json");
        await File.WriteAllTextAsync(path, "{\"schema\":2,\"kind\":\"lithos-probe\"," + invalid + "}");
        await Assert.ThrowsAsync<InvalidDataException>(() => _reader.ReadAsync(path));
    }

    [Fact]
    public async Task CompressedReportLimitAppliesToExpandedContent()
    {
        string path = Path.Combine(_root.FullName, "oversize.json.gz");
        var whitespace = new byte[64 * 1024];
        Array.Fill(whitespace, (byte)' ');
        await using (var output = File.Create(path))
        await using (var gzip = new GZipStream(output, CompressionLevel.Fastest))
        {
            await gzip.WriteAsync("{}"u8.ToArray());
            for (int i = 0; i < 2048; i++) await gzip.WriteAsync(whitespace);
        }
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => _reader.ReadAsync(path));
        Assert.Contains("128 MiB", error.Message);
    }

    [Fact]
    public void ListsOnlyCompletedReportsInsideTheSelectedInstance()
    {
        var logs = _root.CreateSubdirectory("Logs").FullName;
        File.WriteAllText(Path.Combine(logs, "lithosprobe-first.json"), "{}");
        File.WriteAllText(Path.Combine(logs, "lithosprobe-second.json.gz"), "{}");
        File.WriteAllText(Path.Combine(logs, "lithosprobe-pending.json.gz.tmp"), "{}");
        File.WriteAllText(Path.Combine(logs, "other.json"), "{}");
        File.SetLastWriteTimeUtc(Path.Combine(logs, "lithosprobe-first.json"), DateTime.UtcNow.AddMinutes(-1));
        var files = _reader.ListReports(new() { DirectoryPath = _root.FullName });
        Assert.Equal(2, files.Count);
        Assert.EndsWith("lithosprobe-second.json.gz", files[0].Path);
        Assert.Empty(_reader.ListReports(new() { DirectoryPath = Path.Combine(_root.FullName, "other-instance") }));
    }

    [Fact]
    public async Task CapturesWaitForCompletedMatchingReportsAndReleaseGateAfterCancellation()
    {
        var profile = new InstanceProfile { Id = "capture", DirectoryPath = _root.FullName };
        var logs = _root.CreateSubdirectory("Logs").FullName;
        var bridge = new ReportBridge();
        var service = new ServerReportService(bridge);
        using (var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(120)))
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.CaptureAsync(profile, cancellationToken: cancel.Token));

        var background = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bridge.Command = command =>
        {
            Assert.Equal("/probe profiler 2", command);
            _ = Task.Run(async () =>
            {
                try
                {
                    await WriteReport(Path.Combine(logs, "lithosprobe-health.json.gz"), HealthReport());
                    var target = Path.Combine(logs, "lithosprobe-profile.json.gz");
                    await File.WriteAllTextAsync(target, "incomplete gzip");
                    await Task.Delay(500);
                    await WriteReport(target, HealthReport(new()));
                    background.SetResult();
                }
                catch (Exception ex) { background.SetException(ex); }
            });
            return Task.CompletedTask;
        };
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        try
        {
            var captured = await service.CaptureAsync(profile, 2, deadline.Token);
            Assert.EndsWith("lithosprobe-profile.json.gz", captured.Path);
            Assert.NotNull((await service.ReadAsync(captured.Path)).Profile);
        }
        finally { await background.Task; }
    }

    [Fact]
    public void CorrelationRequiresVaryingPairedMeasurements()
    {
        var tier = new PerformanceTier
        {
            Times = [1, 2, 3, 4, 5, 6, 7], Values = new()
            {
                ["x"] = [1, 2, null, 4, 5, 6, 7], ["y"] = [2, 4, 6, 8, 10, 12, 14],
                ["constant"] = [3, 3, 3, 3, 3, 3, 3], ["short"] = [1, 2]
            }
        };
        Assert.Equal(1, ServerReportView.Correlation(tier, "x", "y")!.Value, 10);
        Assert.Null(ServerReportView.Correlation(tier, "constant", "y"));
        Assert.Null(ServerReportView.Correlation(tier, "short", "y"));
    }

    [Fact]
    public void CallTreePreservesDepthPathAndCollapsedChildren()
    {
        var profile = new PerformanceProfile { TotalSamples = 10, Threads =
        [
            new() { Name = "Main", Samples = 10, Managed = 10, Children =
            [
                new() { Name = "Tick", Full = "Server.Tick()", Total = 10, Self = 2, Children =
                [new() { Name = "World", Full = "World.Step()", Total = 8, Self = 8 }] }
            ] }
        ] };
        var roots = ServerReportView.CreateCallTree(profile);
        Assert.Single(ServerReportView.VisibleCallRows(roots));
        roots[0].Expanded = true;
        Assert.Equal(2, ServerReportView.VisibleCallRows(roots).Count());
        roots[0].Children[0].Expanded = true;
        var leaf = ServerReportView.VisibleCallRows(roots).Last();
        Assert.Equal(2, leaf.Depth);
        Assert.Equal("80%", leaf.Share);
        Assert.Contains("Main" + Environment.NewLine + "→ Server.Tick()" + Environment.NewLine + "→ World.Step()", leaf.Path);
        roots[0].Expanded = false;
        Assert.Single(ServerReportView.VisibleCallRows(roots));
    }

    private static ServerPerformanceReport HealthReport(PerformanceProfile? profile = null) => new()
    {
        Schema = 2, Kind = "lithos-probe", GeneratedAt = DateTimeOffset.UtcNow, Profile = profile
    };

    private static async Task WriteReport(string path, ServerPerformanceReport report)
    {
        await using var output = File.Create(path);
        if (path.EndsWith(".gz"))
        {
            await using var gzip = new GZipStream(output, CompressionLevel.Fastest, leaveOpen: true);
            await JsonSerializer.SerializeAsync(gzip, report, JsonOptions);
        }
        else await JsonSerializer.SerializeAsync(output, report, JsonOptions);
    }

    public void Dispose() => _root.Delete(true);

    private sealed class ReportBridge : IServerBridgeService
    {
        public Func<string, Task> Command { get; set; } = _ => Task.CompletedTask;
        public Task<ServerBridgeSettings> LoadSettingsAsync(InstanceProfile p, CancellationToken token = default) => Task.FromResult(new ServerBridgeSettings());
        public Task<ServerBridgeRuntimeStatus> GetRuntimeStatusAsync(InstanceProfile p, CancellationToken token = default) => Task.FromResult(new ServerBridgeRuntimeStatus { State = ServerBridgeRuntimeState.Ready });
        public Task ExecuteCommandAsync(InstanceProfile p, string command, CancellationToken token = default) => Command(command);
        public Task SaveSettingsAsync(InstanceProfile p, ServerBridgeSettings s, CancellationToken token = default) => throw new NotSupportedException();
        public Task EnsureServerBridgeModDeployedAsync(InstanceProfile p, CancellationToken token = default, bool enableMod = true) => throw new NotSupportedException();
        public bool IsServerBridgeModInstalled(InstanceProfile p) => throw new NotSupportedException();
        public Task<ServerBridgeDeployment> InspectDeploymentAsync(InstanceProfile p, CancellationToken token = default) => throw new NotSupportedException();
        public Task<bool> GetServerBridgeModEnabledAsync(InstanceProfile p, CancellationToken token = default) => throw new NotSupportedException();
        public Task SetServerBridgeModEnabledAsync(InstanceProfile p, bool enabled, CancellationToken token = default) => throw new NotSupportedException();
        public Task RotateAccessTokenAsync(InstanceProfile p, CancellationToken token = default) => throw new NotSupportedException();
        public Task<ServerBridgeQueryResult> QueryAsync(InstanceProfile p, string method, JsonObject? args = null, CancellationToken token = default) => throw new NotSupportedException();
        public Task<ServerBridgeSubscription> SubscribeAsync(InstanceProfile p, ServerBridgeSubscriptionOptions options, Func<ServerBridgeEvent, Task> handler, CancellationToken token = default) => throw new NotSupportedException();
    }
}
