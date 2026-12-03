using System.Text.Json;
using System.Text.RegularExpressions;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Logging;

namespace LauncherGo.Services.Players;

internal sealed class PlayerReviewState
{
    public const string FileName = "player-review.json";
    public Dictionary<string, string[]> Bans { get; set; } = [];
    public Dictionary<string, DateTime> Cleared { get; set; } = [];
}

internal static class RelayPlayerAccess
{
    internal static async Task WatchAsync(string statePath, string dataPath, DateTime started,
        Func<string, CancellationToken, Task> kick, CancellationToken token)
    {
        var files = new Dictionary<string, LogFileCursor>();
        var identified = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var namesByClient = new Dictionary<string, string>();
        var online = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sent = new Dictionary<string, DateTime>();
        var seen = new HashSet<PlayerActivity>();
        var bans = new Dictionary<string, string[]>();
        var revision = (Time: DateTime.MinValue, Size: -1L);
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(500));
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                try
                {
                    var info = new FileInfo(statePath);
                    if (!info.Exists) { bans.Clear(); continue; }
                    var stamp = (info.LastWriteTimeUtc, info.Length);
                    if (stamp != revision)
                    {
                        using var stream = new FileStream(statePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                        bans = JsonSerializer.Deserialize<PlayerReviewState>(stream)?.Bans ?? [];
                        revision = stamp;
                    }
                    if (bans.Count == 0) continue;
                    var changes = new List<PlayerActivity>();
                    foreach (var name in new[] { "server-main.log", "server-audit.log" })
                    {
                        if (!files.TryGetValue(name, out var cursor)) files[name] = cursor = new();
                        var file = new LogFileSource(Path.Combine(dataPath, "Logs", name), "server");
                        if (cursor.Read(file, false, token, include: e => e.Timestamp >= started.AddSeconds(-1) &&
                            PlayerActivity.Parse(e.RawMessage, e.Timestamp.Value) != null) is not { } batch) continue;
                        changes.AddRange(batch.Entries.Select(e => PlayerActivity.Parse(e.RawMessage, e.Timestamp!.Value)!));
                    }
                    foreach (var e in changes.OrderBy(e => e.At).ThenBy(e => e.Kind))
                    {
                        if (!seen.Add(e)) continue;
                        if (e.Client is { } client && namesByClient.Remove(client, out var previous))
                            Forget(previous);
                        if (e is { Kind: JoinEvent.Identify, Client: { } connected, Uid: { } uid })
                        {
                            Forget(e.Name);
                            namesByClient[connected] = e.Name;
                            identified[e.Name] = uid;
                        }
                        if (e.Kind == JoinEvent.Join && identified.ContainsKey(e.Name)) online.Add(e.Name);
                        if (e.Kind is JoinEvent.Fail or JoinEvent.Leave)
                            Forget(e.Name);
                    }
                    seen.RemoveWhere(e => e.At < DateTime.Now.AddMinutes(-2));
                    foreach (var name in online)
                    {
                        if (!identified.TryGetValue(name, out var uid) || !bans.ContainsKey(uid) ||
                            !Regex.IsMatch(uid, @"\A[A-Za-z0-9_-]+\z") ||
                            DateTime.UtcNow - sent.GetValueOrDefault(uid) < TimeSpan.FromSeconds(4)) continue;
                        sent[uid] = DateTime.UtcNow;
                        await kick(uid, token).ConfigureAwait(false);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or TimeoutException)
                {
                    // A log rotation, state replacement or reconnect is retried on the next poll.
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }

        void Forget(string name)
        {
            online.Remove(name);
            if (!identified.Remove(name, out var uid)) return;
            sent.Remove(uid);
            foreach (var client in namesByClient.Where(pair => pair.Value.Equals(name, StringComparison.OrdinalIgnoreCase)).ToArray())
                namesByClient.Remove(client.Key);
        }
    }
}
