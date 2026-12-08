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
    public string PageUrl => "https://mods.vintagestory.at/" +
        (string.IsNullOrWhiteSpace(UrlAlias)
            ? "show/mod/" + ModId.ToString(CultureInfo.InvariantCulture)
            : Uri.EscapeDataString(UrlAlias.Trim().Trim('/')));

    public string? ImageUrl => IsModDbImage(Logo) ? Logo : null;

    private static bool IsModDbImage(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps &&
        (url.Host.Equals("mods.vintagestory.at", StringComparison.OrdinalIgnoreCase) ||
         url.Host.Equals("moddbcdn.vintagestory.at", StringComparison.OrdinalIgnoreCase));
}

internal sealed record ModDbNewsPost(ModDbNewsItem Item, string Summary);

internal sealed class ModDbDailyNewsScheduler
{
    private static readonly Uri LatestModsUri = new("https://mods.vintagestory.at/api/mods?sortby=lastreleased&order=desc");
    private static readonly HttpClient Http = new(new SocketsHttpHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(30),
        MaxResponseContentBufferSize = 10 * 1024 * 1024
    };

    private readonly string _statePath;
    private readonly Func<IReadOnlyList<ModDbNewsItem>, int?, CancellationToken, Task<IReadOnlyList<ModDbNewsPost>>> _prepare;
    private readonly Func<ModDbNewsItem, string, long, CancellationToken, Task> _publish;
    private readonly Action<string> _log;
    private readonly SemaphoreSlim _operationGate = new(1, 1);
    private NewsCursor? _cursor;

    internal ModDbDailyNewsScheduler(
        string dataDirectory,
        Func<IReadOnlyList<ModDbNewsItem>, int?, CancellationToken, Task<IReadOnlyList<ModDbNewsPost>>> prepare,
        Func<ModDbNewsItem, string, long, CancellationToken, Task> publish,
        Action<string> log)
    {
        _statePath = Path.Combine(dataDirectory, "moddb-daily-news.json");
        _prepare = prepare;
        _publish = publish;
        _log = log;
    }

    internal async Task RunAsync(RobotModDbNewsSettings settings, CancellationToken token)
    {
        var publishTime = TimeOnly.ParseExact(settings.PublishTime, "HH:mm", CultureInfo.InvariantCulture);
        await _operationGate.WaitAsync(token).ConfigureAwait(false);
        try { _cursor = await LoadCursorAsync(token).ConfigureAwait(false); }
        finally { _operationGate.Release(); }

        while (!token.IsCancellationRequested)
        {
            await Task.Delay(DelayUntilNextRun(publishTime), token).ConfigureAwait(false);
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await _operationGate.WaitAsync(token).ConfigureAwait(false);
                    try { await PublishNewModsAsync(settings.GroupId, token).ConfigureAwait(false); }
                    finally { _operationGate.Release(); }
                    break;
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
                catch (Exception ex)
                {
                    _log("[warn] ModDB 每日推送失败，将在 5 分钟后重试。" + ex.Message);
                    await Task.Delay(TimeSpan.FromMinutes(5), token).ConfigureAwait(false);
                }
            }
        }
    }

    internal async Task<int> PushLatestAsync(int maximum, long groupId, CancellationToken token)
    {
        await _operationGate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            _cursor ??= await LoadCursorAsync(token).ConfigureAwait(false);
            var latest = (await FetchLatestAsync(token).ConfigureAwait(false))
                .OrderByDescending(item => item.LastReleasedAtUtc)
                .ThenByDescending(item => item.AssetId)
                .Take(maximum * 10)
                .ToArray();
            var posts = await _prepare(latest, maximum, token).ConfigureAwait(false);
            foreach (var post in posts)
            {
                token.ThrowIfCancellationRequested();
                await _publish(post.Item, post.Summary, groupId, token).ConfigureAwait(false);
                AdvanceCursor(post.Item);
                await SaveCursorAsync(token).ConfigureAwait(false);
            }
            return posts.Count;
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

    internal static IReadOnlyList<ModDbNewsItem> FindUnpublished(
        IEnumerable<ModDbNewsItem> items,
        DateTimeOffset cursorUtc,
        IReadOnlySet<long> publishedAtCursor) => items
            .Where(item => item.LastReleasedAtUtc > cursorUtc ||
                           item.LastReleasedAtUtc == cursorUtc && !publishedAtCursor.Contains(item.AssetId))
            .OrderBy(item => item.LastReleasedAtUtc)
            .ThenBy(item => item.AssetId)
            .ToArray();

    internal static async Task<IReadOnlyList<ModDbNewsItem>> FetchLatestAsync(CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, LatestModsUri);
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

    private async Task PublishNewModsAsync(long groupId, CancellationToken token)
    {
        _cursor ??= await LoadCursorAsync(token).ConfigureAwait(false);
        var unpublished = FindUnpublished(await FetchLatestAsync(token).ConfigureAwait(false),
            _cursor.LastPublishedAtUtc, _cursor.PublishedAtCursor);
        if (unpublished.Count == 0) return;

        var prepared = await _prepare(unpublished, null, token).ConfigureAwait(false);
        var posts = prepared.ToDictionary(post => post.Item.AssetId);
        foreach (var item in unpublished)
        {
            token.ThrowIfCancellationRequested();
            if (posts.TryGetValue(item.AssetId, out var post))
                await _publish(post.Item, post.Summary, groupId, token).ConfigureAwait(false);
            AdvanceCursor(item);
            await SaveCursorAsync(token).ConfigureAwait(false);
            if (post != null) _log("[system] 已推送 ModDB 模组" + item.Name);
        }
    }

    private void AdvanceCursor(ModDbNewsItem item)
    {
        var cursor = _cursor ?? throw new InvalidOperationException("ModDB progress has not been loaded.");
        if (item.LastReleasedAtUtc > cursor.LastPublishedAtUtc)
        {
            cursor.LastPublishedAtUtc = item.LastReleasedAtUtc;
            cursor.PublishedAtCursor.Clear();
        }
        if (item.LastReleasedAtUtc == cursor.LastPublishedAtUtc)
            cursor.PublishedAtCursor.Add(item.AssetId);
    }

    private async Task<NewsCursor> LoadCursorAsync(CancellationToken token)
    {
        if (!File.Exists(_statePath))
        {
            var initial = new NewsCursor(DateTimeOffset.UtcNow, []);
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
            _log("[warn] ModDB 推送进度文件无法读取，已从当前时间重新建立进度。");
        }

        var reset = new NewsCursor(DateTimeOffset.UtcNow, []);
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

    private sealed class NewsCursor(DateTimeOffset lastPublishedAtUtc, HashSet<long> publishedAtCursor)
    {
        public DateTimeOffset LastPublishedAtUtc { get; set; } = lastPublishedAtUtc;
        public HashSet<long> PublishedAtCursor { get; set; } = publishedAtCursor;
    }
}
