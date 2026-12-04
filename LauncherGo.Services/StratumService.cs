using System.IO.Pipes;
using System.Runtime.CompilerServices;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Players;

namespace LauncherGo.Services;

internal sealed class StratumService(ILauncherPreferencesService preferences, InstanceProfileService profiles,
    IServerProcessService processes, IGameRuntimePicker? runtimePicker = null) : IStratumService
{
    private readonly StratumInstallation installation = new(preferences, runtimePicker);
    public IReadOnlyList<StratumBuildInfo> GetBuilds() => installation.Builds();
    public Task RemoveBuildAsync(string build, CancellationToken token) => Task.Run(() => profiles.RemoveStratumBuild(build, token), token);
    public Task<IReadOnlyList<StratumRelease>> GetReleasesAsync(CancellationToken token) => installation.GetReleasesAsync(token);
    public Task<string> InstallAsync(string? source, CancellationToken token = default, IProgress<DownloadProgress>? transfer = null) =>
        installation.InstallAsync(source, token, transfer);
    public Task<string> InstallReleaseAsync(StratumRelease release, CancellationToken token, IProgress<DownloadProgress>? transfer = null) =>
        installation.InstallAsync(null, token, transfer, release);

    public async Task<InstanceProfile> SwitchAsync(string id, ServerEngine engine, string version, string build,
        bool hideBanner, CancellationToken token, string? name = null)
    {
        using var lease = await InstanceStartLock.AcquireAsync([id], token).ConfigureAwait(false);
        var status = await processes.RefreshStatusAsync(id, token).ConfigureAwait(false);
        return await Task.Run(() => profiles.SetEngine(id, engine, version, build, hideBanner, name, status.IsRunning), token).ConfigureAwait(false);
    }

    public StratumConfigFile ReadConfig(InstanceProfile profile, string fileName) => StratumConfiguration.Read(profile, fileName);
    public StratumConfigFile SaveConfig(InstanceProfile profile, StratumConfigFile file) => StratumConfiguration.Save(profile, file);
    public IAsyncEnumerable<JsonElement> ReadMetricsAsync(int gamePid, CancellationToken token) => ReadPipeAsync(gamePid, token);

    internal static async IAsyncEnumerable<JsonElement> ReadPipeAsync(int gamePid, [EnumeratorCancellation] CancellationToken token)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gamePid);
        using var pipe = new NamedPipeClientStream(".", $"stratum-metrics-{gamePid}", PipeDirection.In, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(1800, token).ConfigureAwait(false);
        using var reader = new StreamReader(pipe);
        while (!token.IsCancellationRequested)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(6));
            string? line;
            try { line = await reader.ReadLineAsync(timeout.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { throw new TimeoutException(); }
            if (line == null) yield break;
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("pid", out var pid) ||
                pid.ValueKind != JsonValueKind.Number || !pid.TryGetInt32(out var value) || value != gamePid)
                throw new InvalidDataException(ServiceMessages.Get("StratumStratumMetricsPIDMismatch"));
            yield return root.Clone();
        }
    }
}
