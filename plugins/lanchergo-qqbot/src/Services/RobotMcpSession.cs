using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Encodings.Web;
using System.Collections.Concurrent;
using LauncherGo.Domains.Models;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace LauncherGo.QQBot.Services;

internal sealed class RobotMcpSession : IAsyncDisposable
{
    internal sealed record ToolReply(string Text, bool IsError = false);
    private static readonly HttpClient LocalHttp = new(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
        { Timeout = Timeout.InfiniteTimeSpan };
    private static readonly JsonSerializerOptions CompactJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private readonly McpClient _client;
    private readonly Dictionary<string, McpClientTool> _tools;
    private readonly Func<InstanceProfile[]?> _getScope;
    private readonly ConcurrentDictionary<(string Name, string Args), Lazy<Task<ToolReply>>> _reads = new();
    public JsonNode Definitions { get; }
    public bool IsReadOnly(string name) => _tools.TryGetValue(name, out var tool) && tool.ProtocolTool.Annotations?.ReadOnlyHint == true;

    private RobotMcpSession(McpClient client, IList<McpClientTool> tools, Func<InstanceProfile[]?> getScope)
    {
        _client = client;
        _getScope = getScope;
        var scope = getScope();
        _tools = tools.Where(t => scope == null || IsInstanceTool(t))
            .ToDictionary(t => t.Name, StringComparer.Ordinal);
        var definitions = new JsonArray();
        foreach (var tool in _tools.Values)
        {
            var schema = JsonSerializer.SerializeToNode(tool.ProtocolTool.InputSchema)!;
            if (scope is { Length: 1 } && schema["required"] is JsonArray required)
            {
                var instanceId = required.FirstOrDefault(item => (string?)item == "instanceId");
                if (instanceId != null) required.Remove(instanceId);
            }
            definitions.Add(new JsonObject { ["type"] = "function", ["function"] = new JsonObject
            {
                ["name"] = tool.Name, ["description"] = tool.Description, ["parameters"] = schema
            } });
        }
        Definitions = definitions;
    }

    public static async Task<RobotMcpSession> ConnectAsync(McpSettings settings, Func<InstanceProfile[]?> getScope, CancellationToken token)
    {
        var client = await McpClient.CreateAsync(new HttpClientTransport(new()
        {
            Endpoint = new Uri(settings.Endpoint), TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = "Bearer " + settings.Token }
        }, LocalHttp), cancellationToken: token);
        try { return new RobotMcpSession(client, await client.ListToolsAsync(cancellationToken: token), getScope); }
        catch { await client.DisposeAsync(); throw; }
    }

    private static bool IsInstanceTool(McpClientTool tool) => tool.Name == "list_instances" ||
        tool.ProtocolTool.InputSchema.TryGetProperty("properties", out var fields) && fields.TryGetProperty("instanceId", out _);

    public async Task<ToolReply> CallAsync(string name, string arguments, CancellationToken token)
    {
        var reply = await CallCoreAsync(name, arguments, token);
        return reply with { Text = Limit(reply.Text) };
    }

    // The announcement renderer consumes complete JSON locally. Keep the model's text
    // limits out of this path, but apply the same instance and argument checks.
    public async Task<T> ReadAsync<T>(string name, object arguments, CancellationToken token)
    {
        if (!IsReadOnly(name)) throw new InvalidDataException($"Read-only tool unavailable: {name}");
        var reply = await CallCoreAsync(name, JsonSerializer.Serialize(arguments), token);
        if (reply.IsError) throw new InvalidDataException($"MCP query failed: {name}");
        return JsonSerializer.Deserialize<T>(reply.Text, JsonSerializerOptions.Web)
            ?? throw new InvalidDataException($"Missing tool response: {name}");
    }

    private async Task<ToolReply> CallCoreAsync(string name, string arguments, CancellationToken token)
    {
        var allowed = _getScope();
        if (!_tools.TryGetValue(name, out var tool) || allowed != null && !IsInstanceTool(tool))
            return new("Tool unavailable in this conversation.", true);
        Dictionary<string, object?> args;
        try
        {
            args = JsonSerializer.Deserialize<Dictionary<string, object?>>(arguments)
                ?? throw new JsonException();
        }
        catch (JsonException) { return new("Invalid tool arguments. Supply a JSON object.", true); }
        var schema = tool.ProtocolTool.InputSchema;
        if (args.Keys.Any(key => !schema.TryGetProperty("properties", out var fields) || !fields.TryGetProperty(key, out _)))
            return new("Unknown tool argument. Use the advertised parameter names.", true);

        string? instanceId = null;
        if (allowed != null && name != "list_instances")
        {
            var requested = args.GetValueOrDefault("instanceId");
            string? id = requested switch
            {
                null when allowed.Length == 1 => allowed[0].Id,
                JsonElement { ValueKind: JsonValueKind.String } value => value.GetString(),
                _ => null
            };
            var target = allowed.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (target == null || name == "read_logs" && target.Id == "launcher")
                return new("This instance is not available in this conversation. Use list_instances and specify an authorized instanceId.", true);
            instanceId = target.Id;
            args["instanceId"] = instanceId;
        }

        if (schema.TryGetProperty("properties", out var properties))
        {
            if (name == "list_mods" && properties.TryGetProperty("compact", out _)) args.TryAdd("compact", true);
            if (name == "check_mod_updates" && properties.TryGetProperty("summary", out _)) args.TryAdd("summary", true);
        }
        var readOnly = IsReadOnly(name);
        if (!readOnly) _reads.Clear();
        if (!readOnly || name is not ("list_mods" or "check_mod_updates" or "check_mod_updates_batch" or "get_mod_changelog"))
            return await ExecuteAsync(name, args, allowed, instanceId, token);
        var key = (name, JsonSerializer.Serialize(args.OrderBy(kv => kv.Key, StringComparer.Ordinal)));
        var lookup = _reads.GetOrAdd(key, _ => new(() => ExecuteAsync(name, args, allowed, instanceId, token)));
        try
        {
            var value = await lookup.Value;
            if (value.IsError) _reads.TryRemove(new(key, lookup));
            return value;
        }
        catch { _reads.TryRemove(new(key, lookup)); throw; }
    }

    private async Task<ToolReply> ExecuteAsync(string name, Dictionary<string, object?> args, InstanceProfile[]? allowed, string? instanceId, CancellationToken token)
    {
        var result = await _client.CallToolAsync(name, args, cancellationToken: token);
        if (name == "list_instances" && allowed != null)
        {
            if (result.IsError == true) return new("Could not list instances.", true);
            var ids = allowed.Select(p => p.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return new(FilterRows(result, row => row.TryGetProperty("instanceId", out var id) &&
                id.ValueKind == JsonValueKind.String && ids.Contains(id.GetString()!)));
        }
        if (name == "list_players" && instanceId != null && result.IsError != true)
        {
            // LauncherGo 3.0.0 also returns workspace bans with no associated instance.
            return new(FilterRows(result, row => row.TryGetProperty("instances", out var ids) &&
                ids.ValueKind == JsonValueKind.Array && ids.EnumerateArray().Any(id =>
                    id.ValueKind == JsonValueKind.String && instanceId.Equals(id.GetString(), StringComparison.OrdinalIgnoreCase))));
        }
        var output = string.Join("\n", result.Content.OfType<TextContentBlock>().Select(block => block.Text));
        if (output.Length == 0) output = result.StructuredContent?.ToString() ?? "Completed.";
        if (result.IsError == true) return new(Limit("Tool error: " + output), true);
        if (name is "list_mods" or "check_mod_updates_batch" && output.StartsWith('{'))
        {
            try
            {
                if (JsonNode.Parse(output) is JsonObject page && page["offset"] is JsonValue offset && (page["mods"] ?? page["results"]) is JsonArray rows)
                {
                    int length = 0, keep = 0;
                    foreach (var row in rows)
                    {
                        length += row?.ToJsonString(CompactJson).Length ?? 4;
                        if (length > 8000 && keep > 0) break;
                        keep++;
                    }
                    if (keep < rows.Count)
                    {
                        while (rows.Count > keep) rows.RemoveAt(rows.Count - 1);
                        page["nextOffset"] = offset.GetValue<int>() + keep;
                    }
                    return new(page.ToJsonString(CompactJson));
                }
            }
            catch (JsonException) { /* Older MCP servers may return one JSON object per line. */ }
        }
        return new(output);
    }

    private static string FilterRows(CallToolResult result, Func<JsonElement, bool> include)
    {
        var rows = new List<JsonElement>();
        foreach (var block in result.Content.OfType<TextContentBlock>())
        {
            using var document = JsonDocument.Parse(block.Text);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Array)
                foreach (var item in root.EnumerateArray()) AddRow(item);
            else AddRow(root);
        }
        return JsonSerializer.Serialize(rows);

        void AddRow(JsonElement item)
        {
            if (item.ValueKind == JsonValueKind.Object && include(item))
                rows.Add(item.Clone());
        }
    }

    private static string Limit(string output) => output.Length <= 24000 ? output : output[..24000] + "\n[Tool output truncated]";

    public ValueTask DisposeAsync() => _client.DisposeAsync();
}
