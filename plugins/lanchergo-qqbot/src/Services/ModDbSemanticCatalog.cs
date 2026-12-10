using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;
using LauncherGo.QQBot.Configuration;
using Microsoft.Data.Sqlite;

namespace LauncherGo.QQBot.Services;

internal sealed class ModDbSemanticCatalog
{
    private static readonly HttpClient Http = new(new SocketsHttpHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromMinutes(2),
        MaxResponseContentBufferSize = 20 * 1024 * 1024
    };

    private readonly string _databasePath;
    private readonly Action<string> _log;
    private readonly object _statusLock = new();
    private CancellationTokenSource? _runCts;
    private Task? _runTask;
    private string _activity = "未启动";
    private string _error = "";
    private DateTimeOffset? _lastCatalogSync;
    private string _activeDatabasePath;

    internal ModDbSemanticCatalog(string dataDirectory, Action<string> log)
    {
        _databasePath = Path.Combine(dataDirectory, "moddb-embeddings.db");
        _activeDatabasePath = _databasePath;
        _log = log;
    }

    internal string GetStatus()
    {
        try
        {
            using var connection = Open(_activeDatabasePath);
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*), SUM(CASE WHEN embedding IS NOT NULL THEN 1 ELSE 0 END) FROM mods";
            using var reader = command.ExecuteReader();
            reader.Read();
            var total = reader.GetInt64(0);
            var indexed = reader.IsDBNull(1) ? 0 : reader.GetInt64(1);
            lock (_statusLock)
                return $"{_activity} · 已索引 {indexed}/{total} · 数据同步 {(_lastCatalogSync?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "尚未完成")}" +
                       (_error.Length > 0 ? " · 错误：" + _error : "");
        }
        catch (Exception ex) when (ex is SqliteException or IOException)
        {
            return "索引状态暂不可用：" + ex.Message;
        }
    }

    internal void Start(RobotAiEmbeddingsSettings settings)
    {
        if (_runTask is { IsCompleted: false }) return;
        _runCts?.Dispose();
        _activeDatabasePath = ResolveDatabasePath(settings.DatabasePath);
        _runCts = new CancellationTokenSource();
        _runTask = Task.Run(() => RunAsync(settings with { DatabasePath = ResolveDatabasePath(settings.DatabasePath) }, _runCts.Token));
    }

    internal async Task StopAsync()
    {
        if (_runCts is null) return;
        _runCts.Cancel();
        try { if (_runTask is not null) await _runTask.ConfigureAwait(false); }
        catch (OperationCanceledException) { }
        _runCts.Dispose();
        _runCts = null;
        _runTask = null;
    }

    internal async Task<IReadOnlyList<ModDbNewsItem>> SearchAsync(string query, RobotAiEmbeddingsSettings settings, CancellationToken token)
    {
        var modelKey = ModelKey(settings);
        var vector = await EmbedAsync(settings, [query], token).ConfigureAwait(false);
        using var connection = Open(ResolveDatabasePath(settings.DatabasePath));
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT payload, embedding FROM mods WHERE model_key = $key AND embedding IS NOT NULL";
        command.Parameters.AddWithValue("$key", modelKey);
        using var reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);
        var ranked = new List<(ModDbNewsItem Item, double Score)>();
        while (await reader.ReadAsync(token).ConfigureAwait(false))
        {
            var values = JsonSerializer.Deserialize<float[]>(reader.GetString(1));
            if (values is null || values.Length != vector.Length) continue;
            var score = CosineSimilarity(vector, values);
            var item = DeserializeItem(reader.GetString(0));
            if (item is not null) ranked.Add((item, score));
        }
        return ranked.OrderByDescending(result => result.Score).Take(Math.Clamp(settings.SearchResultCount, 1, 20))
            .Select(result => result.Item).ToArray();
    }

    private async Task RunAsync(RobotAiEmbeddingsSettings settings, CancellationToken token)
    {
        Initialize(settings.DatabasePath);
        var nextRefresh = DateTimeOffset.MinValue;
        while (!token.IsCancellationRequested)
        {
            try
            {
                if (DateTimeOffset.UtcNow >= nextRefresh)
                {
                    SetActivity("同步 ModDB 模组目录", "");
                    await RefreshCatalogAsync(settings.DatabasePath, token).ConfigureAwait(false);
                    nextRefresh = DateTimeOffset.UtcNow.AddHours(Math.Clamp(settings.RefreshHours, 1, 168));
                }
                var completed = await IndexBatchAsync(settings, token).ConfigureAwait(false);
                SetActivity(completed == 0 ? "嵌入索引已完成，等待目录更新" : $"正在生成嵌入，本批 {completed} 个模组", "");
                await Task.Delay(completed == 0 ? TimeSpan.FromMinutes(5) : TimeSpan.FromMinutes(1), token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                SetActivity("索引任务等待重试", ex.Message);
                _log("[warn] ModDB embeddings · " + ex.Message);
                await Task.Delay(TimeSpan.FromMinutes(1), token).ConfigureAwait(false);
            }
        }
        SetActivity("已停止", "");
    }

    private async Task RefreshCatalogAsync(string databasePath, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            "https://mods.vintagestory.at/api/mods?orderby=asset.created&orderdirection=desc");
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("LauncherGo", "3.0"));
        using var response = await Http.SendAsync(request, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync<ModDbPayload>(cancellationToken: token).ConfigureAwait(false);
        if (data?.StatusCode != "200" || data.Mods is not { Count: > 0 } rows)
            throw new InvalidDataException("ModDB did not return the full mod catalog.");
        using var connection = Open(databasePath);
        using var transaction = connection.BeginTransaction();
        var currentIds = new HashSet<long>();
        foreach (var row in rows.Where(row => row.Type.Equals("mod", StringComparison.OrdinalIgnoreCase) && row.ModId > 0 && row.AssetId > 0 && row.Name.Length > 0))
        {
            currentIds.Add(row.AssetId);
            var item = row.ToItem();
            var payload = JsonSerializer.Serialize(item);
            var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "INSERT INTO mods(asset_id,payload,digest) VALUES($id,$payload,$digest) ON CONFLICT(asset_id) DO UPDATE SET payload=$payload,digest=$digest,embedding=CASE WHEN mods.digest=$digest THEN mods.embedding ELSE NULL END,model_key=CASE WHEN mods.digest=$digest THEN mods.model_key ELSE NULL END";
            command.Parameters.AddWithValue("$id", item.AssetId);
            command.Parameters.AddWithValue("$payload", payload);
            command.Parameters.AddWithValue("$digest", digest);
            await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
        }
        using (var remove = connection.CreateCommand())
        {
            remove.Transaction = transaction;
            remove.CommandText = "DELETE FROM mods";
            if (currentIds.Count > 0)
            {
                remove.CommandText += " WHERE asset_id NOT IN (" + string.Join(',', currentIds) + ")";
            }
            await remove.ExecuteNonQueryAsync(token).ConfigureAwait(false);
        }
        await transaction.CommitAsync(token).ConfigureAwait(false);
        lock (_statusLock) _lastCatalogSync = DateTimeOffset.UtcNow;
    }

    private async Task<int> IndexBatchAsync(RobotAiEmbeddingsSettings settings, CancellationToken token)
    {
        var modelKey = ModelKey(settings);
        using var connection = Open(settings.DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT asset_id,payload,digest FROM mods WHERE model_key IS NULL OR model_key <> $key ORDER BY asset_id LIMIT $limit";
        command.Parameters.AddWithValue("$key", modelKey);
        command.Parameters.AddWithValue("$limit", Math.Clamp(settings.BatchSize, 1, 200));
        using var reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);
        var rows = new List<(long Id, string Payload, string Digest, ModDbNewsItem Item)>();
        while (await reader.ReadAsync(token).ConfigureAwait(false))
        {
            var payload = reader.GetString(1);
            var item = DeserializeItem(payload);
            if (item is not null) rows.Add((reader.GetInt64(0), payload, reader.GetString(2), item));
        }
        reader.Close();
        if (rows.Count == 0) return 0;
        var texts = rows.Select(row => string.Join("\n", row.Item.Name, row.Item.Summary, string.Join(" ", row.Item.Tags), row.Item.Author, row.Item.Side)).ToArray();
        var embeddings = await EmbedBatchAsync(settings, texts, token).ConfigureAwait(false);
        using var transaction = connection.BeginTransaction();
        for (var index = 0; index < rows.Count; index++)
        {
            using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = "UPDATE mods SET embedding=$embedding,model_key=$key WHERE asset_id=$id AND digest=$digest";
            update.Parameters.AddWithValue("$embedding", JsonSerializer.Serialize(embeddings[index]));
            update.Parameters.AddWithValue("$key", modelKey);
            update.Parameters.AddWithValue("$id", rows[index].Id);
            update.Parameters.AddWithValue("$digest", rows[index].Digest);
            await update.ExecuteNonQueryAsync(token).ConfigureAwait(false);
        }
        await transaction.CommitAsync(token).ConfigureAwait(false);
        return rows.Count;
    }

    private static async Task<float[]> EmbedAsync(RobotAiEmbeddingsSettings settings, string[] input, CancellationToken token) =>
        (await EmbedBatchAsync(settings, input, token).ConfigureAwait(false))[0];

    private static async Task<float[][]> EmbedBatchAsync(RobotAiEmbeddingsSettings settings, string[] input, CancellationToken token)
    {
        var url = GetEmbeddingEndpoint(settings.BaseUrl);
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        if (!string.IsNullOrWhiteSpace(settings.ApiKey)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey.Trim());
        request.Content = JsonContent.Create(new { model = settings.Model.Trim(), input });
        using var response = await Http.SendAsync(request, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
        var data = document.RootElement.GetProperty("data").EnumerateArray()
            .Select(row => (Index: row.GetProperty("index").GetInt32(), Values: row.GetProperty("embedding").EnumerateArray().Select(value => value.GetSingle()).ToArray()))
            .OrderBy(row => row.Index).Select(row => row.Values).ToArray();
        if (data.Length != input.Length || data.Length == 0 || data.Any(vector => vector.Length != data[0].Length || vector.Any(value => !float.IsFinite(value))))
            throw new InvalidDataException("The embedding service returned invalid vectors.");
        return data;
    }

    internal static Uri GetEmbeddingEndpoint(string baseUrl)
    {
        if (!Uri.TryCreate(baseUrl.Trim(), UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") ||
            uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0)
            throw new InvalidDataException("Enter a valid HTTP or HTTPS embeddings service URL.");
        return uri.AbsolutePath.EndsWith("/embeddings", StringComparison.OrdinalIgnoreCase)
            ? uri : new Uri(uri.AbsoluteUri.TrimEnd('/') + "/embeddings");
    }

    private static string ModelKey(RobotAiEmbeddingsSettings settings) => settings.BaseUrl.TrimEnd('/') + "|" + settings.Model.Trim();
    private static double CosineSimilarity(float[] left, float[] right)
    {
        double dot = 0, leftLength = 0, rightLength = 0;
        for (var index = 0; index < left.Length; index++)
        {
            dot += left[index] * right[index];
            leftLength += left[index] * left[index];
            rightLength += right[index] * right[index];
        }
        return leftLength == 0 || rightLength == 0 ? -1 : dot / Math.Sqrt(leftLength * rightLength);
    }

    private static ModDbNewsItem? DeserializeItem(string payload) => JsonSerializer.Deserialize<ModDbNewsItem>(payload);
    private string ResolveDatabasePath(string configured) => string.IsNullOrWhiteSpace(configured) ? _databasePath : Path.GetFullPath(configured);
    private SqliteConnection Open(string? path = null)
    {
        var resolved = path ?? _databasePath;
        Directory.CreateDirectory(Path.GetDirectoryName(resolved)!);
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = resolved }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE IF NOT EXISTS mods(asset_id INTEGER PRIMARY KEY,payload TEXT NOT NULL,digest TEXT NOT NULL,embedding TEXT,model_key TEXT); CREATE INDEX IF NOT EXISTS ix_mods_model_key ON mods(model_key)";
        command.ExecuteNonQuery();
        return connection;
    }

    private void Initialize(string path) { using var connection = Open(path); }
    private void SetActivity(string activity, string error) { lock (_statusLock) { _activity = activity; _error = error; } }

    private sealed class ModDbPayload
    {
        [JsonPropertyName("statuscode")]
        public string StatusCode { get; set; } = "";
        [JsonPropertyName("mods")]
        public List<ModDbRow>? Mods { get; set; }
    }
    private sealed class ModDbRow
    {
        [JsonPropertyName("modid")]
        public long ModId { get; set; }
        [JsonPropertyName("assetid")]
        public long AssetId { get; set; }
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";
        [JsonPropertyName("author")]
        public string Author { get; set; } = "";
        [JsonPropertyName("summary")]
        public string Summary { get; set; } = "";
        [JsonPropertyName("side")]
        public string Side { get; set; } = "";
        [JsonPropertyName("type")]
        public string Type { get; set; } = "";
        [JsonPropertyName("urlalias")]
        public string? UrlAlias { get; set; }
        [JsonPropertyName("logo")]
        public string? Logo { get; set; }
        [JsonPropertyName("tags")]
        public List<string>? Tags { get; set; }
        [JsonPropertyName("lastreleased")]
        public string LastReleased { get; set; } = "";
        public ModDbNewsItem ToItem() => new(ModId, AssetId, Name.Trim(), Author.Trim(), Summary.Trim(), Side.Trim(), UrlAlias, Logo, Tags ?? [],
            DateTimeOffset.TryParse(LastReleased, out var date) ? date : DateTimeOffset.UnixEpoch);
    }
}
