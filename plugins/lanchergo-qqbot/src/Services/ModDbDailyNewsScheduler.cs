using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using LauncherGo.QQBot.Configuration;

namespace LauncherGo.QQBot.Services;

internal sealed record ModDbNewsItem(
    long ModId,
    long AssetId,
    string Name,
    string Author,
    string Summary,
    string Side,
    string? UrlAlias,
    string? Logo,
    IReadOnlyList<string> Tags,
    DateTimeOffset LastReleasedAtUtc)
{
    public bool FromNewReleases { get; init; }
    public string? LatestVersion { get; init; }
    public string? LatestChangelog { get; init; }
    public string AuthorKey => string.IsNullOrWhiteSpace(Author) ? "mod:" + ModId : Author.Trim();

    public string PageUrl => ResolvePageUrl(UrlAlias, AssetId) ?? "";

    internal static string? ResolvePageUrl(string? alias, long assetId)
    {
        var slug = alias?.Trim().Trim('/');
        if (!string.IsNullOrWhiteSpace(slug) && slug is not ("." or "..") && !slug.Contains('/') && !slug.Contains('\\'))
            return "https://mods.vintagestory.at/" + Uri.EscapeDataString(slug);
        return assetId > 0 ? "https://mods.vintagestory.at/show/mod/" + assetId.ToString(CultureInfo.InvariantCulture) : null;
    }

    public string? ImageUrl => IsModDbImage(Logo) ? Logo : null;

    private static bool IsModDbImage(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps &&
        (url.Host.Equals("mods.vintagestory.at", StringComparison.OrdinalIgnoreCase) ||
         url.Host.Equals("moddbcdn.vintagestory.at", StringComparison.OrdinalIgnoreCase));
}

internal sealed record ModDbNewsPost(ModDbNewsItem Item, string Summary);

internal sealed class ModDbDailyNewsScheduler
{
    private static readonly HttpClient Http = new(new SocketsHttpHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(30),
        MaxResponseContentBufferSize = 10 * 1024 * 1024
    };

    private readonly string _statePath;
    private readonly Func<IReadOnlyList<ModDbNewsItem>, int?, CancellationToken, Task<IReadOnlyList<ModDbNewsPost>>> _prepare;
    private readonly Func<ModDbNewsItem, string, long, CancellationToken, Task> _publish;
    private readonly Func<bool, int, CancellationToken, Task<IReadOnlyList<ModDbNewsItem>>> _fetch;
    private readonly Action<string> _log;
    private readonly SemaphoreSlim _operationGate = new(1, 1);
    private NewsCursor? _cursor;

    internal ModDbDailyNewsScheduler(
        string dataDirectory,
        Func<IReadOnlyList<ModDbNewsItem>, int?, CancellationToken, Task<IReadOnlyList<ModDbNewsPost>>> prepare,
        Func<ModDbNewsItem, string, long, CancellationToken, Task> publish,
        Action<string> log,
        Func<bool, int, CancellationToken, Task<IReadOnlyList<ModDbNewsItem>>>? fetch = null)
    {
        _statePath = Path.Combine(dataDirectory, "moddb-daily-news.json");
        _prepare = prepare;
        _publish = publish;
        _log = log;
        _fetch = fetch ?? FetchLatestAsync;
    }

    internal async Task RunAsync(RobotModDbNewsSettings settings, CancellationToken token)
    {
        var dailyTime = settings.Enabled ? TimeOnly.ParseExact(settings.PublishTime, "HH:mm", CultureInfo.InvariantCulture) : default;
        var start = settings.IntervalEnabled ? TimeOnly.ParseExact(settings.WindowStart, "HH:mm", CultureInfo.InvariantCulture) : default;
        var end = settings.IntervalEnabled ? TimeOnly.ParseExact(settings.WindowEnd, "HH:mm", CultureInfo.InvariantCulture) : default;
        var now = DateTime.Now;
        var dailyDue = settings.Enabled ? now + DelayUntilNextRun(dailyTime, now) : DateTime.MaxValue;
        var intervalDue = settings.IntervalEnabled ? NextInterval(now, start, end, settings.IntervalMinutes) : DateTime.MaxValue;
        while (!token.IsCancellationRequested)
        {
            bool daily = dailyDue <= intervalDue;
            var due = daily ? dailyDue : intervalDue;
            if (due == DateTime.MaxValue) return;
            var delay = due - DateTime.Now;
            if (delay > TimeSpan.Zero) await Task.Delay(delay, token).ConfigureAwait(false);
            bool retryDaily = false;
            try
            {
                // If both schedules coincide, the daily digest covers this slot.
                await PushBatchAsync(daily ? 10 : settings.IntervalCount, settings.GroupId, true,
                    daily ? null : () => InWindow(TimeOnly.FromDateTime(DateTime.Now), start, end), token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                _log("[warn] ModDB 自动推送失败。" + ex.Message);
                retryDaily = daily;
            }
            now = DateTime.Now;
            if (daily) dailyDue = retryDaily ? now.AddMinutes(5) : now + DelayUntilNextRun(dailyTime, now);
            if (settings.IntervalEnabled && intervalDue <= now)
                intervalDue = NextInterval(now, start, end, settings.IntervalMinutes);
        }
    }

    internal static bool InWindow(TimeOnly time, TimeOnly start, TimeOnly end) =>
        start == end || time.IsBetween(start, end);

    internal static DateTime NextInterval(DateTime now, TimeOnly start, TimeOnly end, int minutes)
    {
        var opening = now.Date + start.ToTimeSpan();
        if (now < opening) opening = opening.AddDays(-1);
        var nextOpening = opening.AddDays(1);
        var step = TimeSpan.FromMinutes(minutes);
        var next = opening.AddTicks(((now - opening).Ticks / step.Ticks + 1) * step.Ticks);
        var closing = start == end ? nextOpening : opening + (end - start);
        return next < closing ? next : nextOpening;
    }

    internal Task<int> PushLatestAsync(int maximum, long groupId, CancellationToken token) =>
        PushBatchAsync(maximum, groupId, false, null, token);

    internal async Task<int> PushBatchAsync(int maximum, long groupId, bool automatic, Func<bool>? windowOpen, CancellationToken token)
    {
        await _operationGate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (windowOpen?.Invoke() == false) return 0;
            _cursor ??= await LoadCursorAsync(token).ConfigureAwait(false);
            if (!_cursor.Groups.TryGetValue(groupId, out var group))
                _cursor.Groups[groupId] = group = new GroupHistory();

            var candidateCount = Math.Max(50, maximum * 10);
            var feeds = await Task.WhenAll(_fetch(true, candidateCount, token), _fetch(false, candidateCount, token)).ConfigureAwait(false);
            var authors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var selected = new HashSet<long>();
            var posts = new List<ModDbNewsPost>();
            async Task SelectFeed(bool newReleases, int quota)
            {
                if (quota <= 0) return;
                var ranked = newReleases ? feeds[0] : feeds[1];
                var candidates = ranked.Where(item => !authors.Contains(item.AuthorKey) && !selected.Contains(item.ModId) &&
                    (!automatic || (!_cursor.AlreadyPublished(item) &&
                        (!group.Releases.TryGetValue(item.ModId, out var sent) || (!newReleases && item.LastReleasedAtUtc > sent)))))
                    .DistinctBy(item => item.ModId)
                    .Select(item => item with { FromNewReleases = newReleases }).ToArray();
                if (candidates.Length == 0) return;
                foreach (var post in await _prepare(candidates, quota, token).ConfigureAwait(false))
                {
                    posts.Add(post);
                    authors.Add(post.Item.AuthorKey);
                    selected.Add(post.Item.ModId);
                }
            }

            bool updatesFirst = automatic && maximum % 2 == 1 && group.UpdatesFirst;
            int firstQuota = (maximum + 1) / 2;
            await SelectFeed(!updatesFirst, firstQuota).ConfigureAwait(false);
            bool firstQuotaFilled = posts.Count == firstQuota;
            bool interval = windowOpen != null;
            await SelectFeed(updatesFirst, interval ? maximum - posts.Count : maximum / 2).ConfigureAwait(false);
            if (interval && posts.Count < maximum && firstQuotaFilled)
                await SelectFeed(!updatesFirst, maximum - posts.Count).ConfigureAwait(false);

            int delivered = 0;
            foreach (var post in posts)
            {
                token.ThrowIfCancellationRequested();
                if (windowOpen?.Invoke() == false) break;
                await _publish(post.Item, post.Summary, groupId, token).ConfigureAwait(false);
                group.Releases[post.Item.ModId] = post.Item.LastReleasedAtUtc;
                if (automatic && maximum % 2 == 1) group.UpdatesFirst = !updatesFirst;
                await SaveCursorAsync(CancellationToken.None).ConfigureAwait(false);
                delivered++;
            }
            return delivered;
        }
        finally { _operationGate.Release(); }
    }

    internal static TimeSpan DelayUntilNextRun(TimeOnly publishTime, DateTime? localNow = null)
    {
        var now = localNow ?? DateTime.Now;
        var nextRun = DateTime.SpecifyKind(now.Date + publishTime.ToTimeSpan(), now.Kind);
        if (nextRun <= now) nextRun = nextRun.AddDays(1);
        return nextRun - now;
    }

    private static async Task<IReadOnlyList<ModDbNewsItem>> FetchLatestAsync(bool newReleases, int limit, CancellationToken token)
    {
        var sort = newReleases ? "created" : "lastreleased";
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"https://mods.vintagestory.at/api/mods?orderby={sort}&orderdirection=desc&limit={limit}");
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("LauncherGo", "3.0"));
        using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseContentRead, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<ModDbResponse>(cancellationToken: token).ConfigureAwait(false)
            ?? throw new InvalidDataException("ModDB returned an empty response.");
        if (payload.StatusCode != "200" || payload.Mods is null)
            throw new InvalidDataException("ModDB returned an invalid mod list.");

        return payload.Mods
            .Where(mod => string.Equals(mod.Type, "mod", StringComparison.OrdinalIgnoreCase) && mod.ModId > 0 && mod.AssetId > 0 &&
                          !string.IsNullOrWhiteSpace(mod.Name) && DateTimeOffset.TryParseExact(
                              mod.LastReleased, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                              DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out _))
            .Select(mod => new ModDbNewsItem(
                mod.ModId, mod.AssetId, mod.Name.Trim(), mod.Author?.Trim() ?? "", mod.Summary?.Trim() ?? "",
                mod.Side?.Trim() ?? "", mod.UrlAlias, mod.Logo, mod.Tags ?? [],
                DateTimeOffset.ParseExact(mod.LastReleased, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)))
            .ToArray();
    }

    private async Task<NewsCursor> LoadCursorAsync(CancellationToken token)
    {
        if (!File.Exists(_statePath))
        {
            var initial = new NewsCursor();
            _cursor = initial;
            await SaveCursorAsync(token).ConfigureAwait(false);
            return initial;
        }
        try
        {
            await using var file = File.OpenRead(_statePath);
            var cursor = await JsonSerializer.DeserializeAsync<NewsCursor>(file, cancellationToken: token).ConfigureAwait(false);
            if (cursor is not null && cursor.PublishedAtCursor is not null) return cursor;
        }
        catch (JsonException)
        {
            _log("[warn] ModDB 推送进度文件无法读取，将重新记录已发送模组。");
        }

        var reset = new NewsCursor();
        _cursor = reset;
        await SaveCursorAsync(token).ConfigureAwait(false);
        return reset;
    }

    private async Task SaveCursorAsync(CancellationToken token)
    {
        if (_cursor is null) return;
        Directory.CreateDirectory(Path.GetDirectoryName(_statePath)!);
        var temporaryPath = _statePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var file = File.Create(temporaryPath))
                await JsonSerializer.SerializeAsync(file, _cursor, cancellationToken: token).ConfigureAwait(false);
            File.Move(temporaryPath, _statePath, true);
        }
        finally { File.Delete(temporaryPath); }
    }

    private sealed class ModDbResponse
    {
        [JsonPropertyName("statuscode")] public string StatusCode { get; set; } = string.Empty;
        [JsonPropertyName("mods")] public List<ModDbRow>? Mods { get; set; }
    }

    private sealed class ModDbRow
    {
        [JsonPropertyName("modid")] public long ModId { get; set; }
        [JsonPropertyName("assetid")] public long AssetId { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("author")] public string Author { get; set; } = string.Empty;
        [JsonPropertyName("summary")] public string Summary { get; set; } = string.Empty;
        [JsonPropertyName("side")] public string Side { get; set; } = string.Empty;
        [JsonPropertyName("type")] public string Type { get; set; } = string.Empty;
        [JsonPropertyName("urlalias")] public string? UrlAlias { get; set; }
        [JsonPropertyName("logo")] public string? Logo { get; set; }
        [JsonPropertyName("tags")] public List<string>? Tags { get; set; }
        [JsonPropertyName("lastreleased")] public string LastReleased { get; set; } = string.Empty;
    }

    private sealed class GroupHistory
    {
        public Dictionary<long, DateTimeOffset> Releases { get; set; } = [];
        public bool UpdatesFirst { get; set; }
    }

    private sealed class NewsCursor
    {
        // Keep the previous scheduler's watermark when upgrading an existing connection.
        public DateTimeOffset LastPublishedAtUtc { get; set; }
        public HashSet<long> PublishedAtCursor { get; set; } = [];
        public Dictionary<long, GroupHistory> Groups { get; set; } = [];
        public bool AlreadyPublished(ModDbNewsItem item) => item.LastReleasedAtUtc < LastPublishedAtUtc ||
            item.LastReleasedAtUtc == LastPublishedAtUtc && PublishedAtCursor.Contains(item.AssetId);
    }
}
