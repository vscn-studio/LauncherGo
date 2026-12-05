using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk.Hosting;

namespace LauncherGo.Ui.Configuration;

internal sealed class InstanceModChecks(string workspace, string profileId, IModUpdateService updates,
    Func<LauncherPreferences> loadPreferences)
{
    private const int ParallelChecks = 6;
    private readonly string _directory = Path.Combine(workspace, ".runtime", "mod-updates",
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(profileId.ToUpperInvariant()))));
    private readonly Dictionary<(string Id, string Version), ModUpdateCheckCacheEntry> _entries = [];
    private Task? _loading;
    private Task _saving = Task.CompletedTask;
    private CancellationTokenSource? _checking;
    private Task _scan = Task.CompletedTask;
    public bool IsChecking => _checking != null;
    public bool CanUnload => !IsChecking && _loading?.IsCompleted != false && _saving.IsCompleted && StorageError == null;
    public bool CancelRequested => _checking?.IsCancellationRequested == true;
    public bool WasCancelled { get; private set; }
    public string? StorageError { get; private set; }
    public int Total { get; private set; }
    public int Completed { get; private set; }
    public int Available { get; private set; }
    public int Failed { get; private set; }
    public string LastMod { get; private set; } = "";
    public string[] WaitingFor { get; private set; } = [];
    public event Action<ModUpdateCheckCacheEntry?>? Changed;

    internal static (string Id, string Version) Key(string id, string version) =>
        (id.Trim().ToUpperInvariant(), version.Trim().ToUpperInvariant());

    public static bool CanCheck(ModEntry mod) => !string.IsNullOrWhiteSpace(mod.ModId) &&
        !string.IsNullOrWhiteSpace(mod.Version) && !mod.Version.Trim().Equals("unknown", StringComparison.OrdinalIgnoreCase);

    public ModUpdateCheckCacheEntry? Find(ModEntry mod) => _entries.GetValueOrDefault(Key(mod.ModId, mod.Version));
    public Task LoadAsync() => _loading ??= LoadCoreAsync();

    private async Task LoadCoreAsync()
    {
        try
        {
            var stored = await Task.Run(() =>
            {
                if (ReadStored() is { } entries) return entries;
                var preferences = loadPreferences();
                var legacyWorkspace = preferences.ModUpdateChecksWorkspaceRoot ?? preferences.WorkspaceRoot;
                return string.Equals(workspace, legacyWorkspace, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)
                    ? preferences.ModUpdateChecks.Values.ToArray() : [];
            });
            foreach (var entry in stored.Where(IsForProfile)) Merge(_entries, entry);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            StorageError = ex.Message;
        }
    }

    private ModUpdateCheckCacheEntry[]? ReadStored() =>
        BackgroundHostFiles.Read<ModUpdateCheckCacheEntry[]>(Path.Combine(_directory, "checks.json"));

    private bool IsForProfile(ModUpdateCheckCacheEntry? entry) =>
        entry != null && string.Equals(entry.ProfileId, profileId, StringComparison.OrdinalIgnoreCase) &&
        !string.IsNullOrWhiteSpace(entry.ModId) && !string.IsNullOrWhiteSpace(entry.CurrentVersion);

    private static ModUpdateCheckCacheEntry Merge(Dictionary<(string Id, string Version), ModUpdateCheckCacheEntry> entries, ModUpdateCheckCacheEntry item)
    {
        var key = Key(item.ModId, item.CurrentVersion);
        if (entries.TryGetValue(key, out var other))
        {
            if (other.CheckedAtUtc > item.CheckedAtUtc) (item, other) = (other, item);
            if (item.Status == "Failed" && item.Result == null && other.Result != null)
                item = new ModUpdateCheckCacheEntry
                {
                    ProfileId = item.ProfileId, ModId = item.ModId, CurrentVersion = item.CurrentVersion,
                    Status = item.Status, Error = item.Error, CheckedAtUtc = item.CheckedAtUtc,
                    Result = other.Result, HasReleaseDetails = other.HasReleaseDetails
                };
        }
        return entries[key] = item;
    }

    // A completed inventory can retire old installed versions. Partial checks only update their own entries.
    private Task SaveAsync(IReadOnlyCollection<ModUpdateCheckCacheEntry> changes,
        HashSet<(string Id, string Version)>? installed = null, DateTimeOffset scanStarted = default)
    {
        void Prune(Dictionary<(string Id, string Version), ModUpdateCheckCacheEntry> entries)
        {
            if (installed == null) return;
            foreach (var (key, entry) in entries)
                if (entry.CheckedAtUtc < scanStarted && !installed.Contains(key)) entries.Remove(key);
        }

        Prune(_entries);
        var initial = _entries.Values.ToArray();
        var previous = _saving;
        return _saving = Write();
        async Task Write()
        {
            await previous;
            try
            {
                bool retry = StorageError != null;
                await Task.Run(async () =>
                {
                    using var guard = await BackgroundHostFiles.AcquireControlAsync(_directory, default);
                    var merged = new Dictionary<(string Id, string Version), ModUpdateCheckCacheEntry>();
                    foreach (var entry in (ReadStored() ?? initial).Where(IsForProfile)) Merge(merged, entry);
                    foreach (var entry in retry ? initial : changes) Merge(merged, entry);
                    Prune(merged);
                    await BackgroundHostFiles.WriteAsync(Path.Combine(_directory, "checks.json"), merged.Values);
                });
                StorageError = null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                StorageError = ex.Message;
            }
        }
    }

    public Task StartAsync(IReadOnlyList<ModEntry> mods)
    {
        if (IsChecking) return _scan;
        _checking = new();
        return _scan = RunAsync(mods, _checking);
    }

    public void Cancel()
    {
        if (_checking == null || CancelRequested) return;
        _checking.Cancel();
        Changed?.Invoke(null);
    }

    public async Task DrainAsync()
    {
        Cancel();
        await _scan;
        if (_loading != null) await _loading;
        await _saving;
    }

    private async Task RunAsync(IReadOnlyList<ModEntry> mods, CancellationTokenSource source)
    {
        var scanStarted = DateTimeOffset.UtcNow;
        var groups = mods.Where(CanCheck).GroupBy(m => Key(m.ModId, m.Version)).ToArray();
        Total = groups.Sum(group => group.Count());
        Completed = Available = Failed = 0;
        WasCancelled = false;
        LastMod = "";
        var changes = new List<ModUpdateCheckCacheEntry>(groups.Length);
        var pending = new Dictionary<Task<ModUpdateCheckCacheEntry>, (ModEntry Mod, int Count)>();
        int next = 0;
        void FillSlots()
        {
            while (next < groups.Length && pending.Count < ParallelChecks && !source.IsCancellationRequested)
            {
                var group = groups[next++];
                var mod = group.First();
                pending.Add(CheckAsync(mod, source.Token), (mod, group.Count()));
            }
            WaitingFor = pending.Values.Select(target => target.Mod.Name).ToArray();
        }
        try
        {
            Changed?.Invoke(null);
            await LoadAsync();
            FillSlots();
            Changed?.Invoke(null);
            while (pending.Count > 0)
            {
                var task = await Task.WhenAny(pending.Keys);
                pending.Remove(task, out var target);
                ModUpdateCheckCacheEntry received;
                try { received = await task; }
                catch (OperationCanceledException) when (source.IsCancellationRequested) { continue; }
                changes.Add(received);
                var entry = Merge(_entries, received);
                Completed += target.Count;
                if (entry.Status == "Failed") Failed += target.Count;
                if (entry.Result?.IsUpdateAvailable == true) Available += target.Count;
                LastMod = target.Mod.Name;
                FillSlots();
                Changed?.Invoke(entry);
            }
            WasCancelled = source.IsCancellationRequested && Completed < Total;
            if (changes.Count > 0)
                await SaveAsync(changes, WasCancelled ? null : groups.Select(group => group.Key).ToHashSet(), scanStarted);
        }
        finally
        {
            WaitingFor = [];
            _checking = null;
            source.Dispose();
            Changed?.Invoke(null);
        }
    }

    private async Task<ModUpdateCheckCacheEntry> CheckAsync(ModEntry mod, CancellationToken token)
    {
        var checkedAt = DateTimeOffset.UtcNow;
        ModUpdateCheckResult? result = null;
        string? error = null;
        try { result = await updates.CheckAsync(mod, token).ConfigureAwait(false); }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception ex) { error = ex.Message; }
        return new ModUpdateCheckCacheEntry
        {
            ProfileId = profileId, ModId = mod.ModId, CurrentVersion = mod.Version, CheckedAtUtc = checkedAt,
            Status = error != null ? "Failed" : result!.IsUpdateAvailable ? "Available" : "Latest",
            Result = result, HasReleaseDetails = result != null, Error = error
        };
    }

    public async Task<ModUpdateCheckResult> ReleasesAsync(ModEntry mod, CancellationToken token)
    {
        await LoadAsync();
        token.ThrowIfCancellationRequested();
        if (Find(mod) is { HasReleaseDetails: true, Result: { } cached }) return cached;
        var received = await CheckAsync(mod, token);
        token.ThrowIfCancellationRequested();
        if (!CanCheck(mod)) throw new InvalidOperationException(received.Error);
        var entry = Merge(_entries, received);
        Changed?.Invoke(entry);
        await SaveAsync([received]);
        Changed?.Invoke(null);
        return entry is { HasReleaseDetails: true, Result: { } result } ? result : throw new InvalidOperationException(entry.Error);
    }
}
