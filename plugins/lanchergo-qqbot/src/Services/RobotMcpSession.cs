using System.Text.Json;
using System.Text.Json.Nodes;
using LauncherGo.Domains.Models;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace LauncherGo.QQBot.Services;

internal sealed class RobotMcpSession : IAsyncDisposable
{
    private static readonly HttpClient LocalHttp = new(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
        { Timeout = Timeout.InfiniteTimeSpan };
    private readonly McpClient _client;
    private readonly Dictionary<string, McpClientTool> _tools;
    private readonly Func<InstanceProfile[]?> _getScope;
    public JsonNode Definitions { get; }

    private RobotMcpSession(McpClient client, IList<McpClientTool> tools, Func<InstanceProfile[]?> getScope)
    {
        _client = client;
        _getScope = getScope;
        var workspace = getScope() == null;
        _tools = tools.Where(t => workspace || IsInstanceTool(t))
            .ToDictionary(t => t.Name, StringComparer.Ordinal);
        Definitions = JsonSerializer.SerializeToNode(_tools.Values.Select(t => new
        {
            type = "function",
            function = new { name = t.Name, description = t.Description, parameters = t.ProtocolTool.InputSchema }
        }))!;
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

    public async Task<string> CallAsync(string name, string arguments, CancellationToken token)
    {
        var allowed = _getScope();
        if (!_tools.TryGetValue(name, out var tool) || allowed != null && !IsInstanceTool(tool))
            return "Tool unavailable in this conversation.";
        Dictionary<string, object?> args;
        try
        {
            args = JsonSerializer.Deserialize<Dictionary<string, object?>>(arguments)
                ?? throw new JsonException();
        }
        catch (JsonException) { return "Invalid tool arguments. Supply a JSON object."; }
        var schema = tool.ProtocolTool.InputSchema;
        if (args.Keys.Any(key => !schema.TryGetProperty("properties", out var fields) || !fields.TryGetProperty(key, out _)))
            return "Unknown tool argument. Use the advertised parameter names.";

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
                return "This instance is not available in this conversation. Use list_instances and specify an authorized instanceId.";
            instanceId = target.Id;
            args["instanceId"] = instanceId;
        }

        var result = await _client.CallToolAsync(name, args, cancellationToken: token);
        if (name == "list_instances" && allowed != null)
        {
            if (result.IsError == true) return "Could not list instances.";
            var ids = allowed.Select(p => p.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return FilterRows(result, row => row.TryGetProperty("instanceId", out var id) &&
                id.ValueKind == JsonValueKind.String && ids.Contains(id.GetString()!));
        }
        if (name == "list_players" && instanceId != null && result.IsError != true)
        {
            // LauncherGo 3.0.0 also returns workspace bans with no associated instance.
            return FilterRows(result, row => row.TryGetProperty("instances", out var ids) &&
                ids.ValueKind == JsonValueKind.Array && ids.EnumerateArray().Any(id =>
                    id.ValueKind == JsonValueKind.String && instanceId.Equals(id.GetString(), StringComparison.OrdinalIgnoreCase)));
        }
        var output = string.Join("\n", result.Content.OfType<TextContentBlock>().Select(block => block.Text));
        if (output.Length == 0) output = result.StructuredContent?.ToString() ?? "Completed.";
        return Limit(result.IsError == true ? "Tool error: " + output : output);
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
        return Limit(JsonSerializer.Serialize(rows));

        void AddRow(JsonElement item)
        {
            if (item.ValueKind == JsonValueKind.Object && include(item))
                rows.Add(item.Clone());
        }
    }

    private static string Limit(string output) => output.Length <= 24000 ? output : output[..24000] + "\n[Tool output truncated]";

    public ValueTask DisposeAsync() => _client.DisposeAsync();
}
