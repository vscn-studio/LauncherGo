using Tomlyn.Parsing;
using Tomlyn.Syntax;

namespace LauncherGo.Ui.Configuration;

internal sealed class FrpMapping
{
    public int SourceIndex { get; init; } = -1;
    public bool Enabled { get; set; } = true;
    public string Name { get; set; } = "";
    public string Type { get; set; } = "tcp";
    public string LocalHost { get; set; } = "127.0.0.1";
    public int LocalPort { get; set; } = 42420;
    public int RemotePort { get; set; } = 42420;
    public bool UsesPlugin { get; set; }
    public bool PortMapping => Type is "tcp" or "udp";
    public IReadOnlyList<string> CustomDomains { get; init; } = [];
    public string LocalService => UsesPlugin || LocalPort == 0 ? "" : Endpoint(LocalHost, LocalPort);

    public IReadOnlyList<string> PublicConnections(string server, string? reported = null)
    {
        if (PortMapping)
        {
            // frpc normally joins serverAddr and ":port". Some clients only report the latter.
            if (!string.IsNullOrWhiteSpace(reported) && reported != server)
            {
                var colon = reported.LastIndexOf(':');
                if (colon >= 0 && ushort.TryParse(reported.AsSpan(colon + 1), out var port) && port > 0)
                {
                    var host = colon == 0 ? server : reported[..colon];
                    if (!string.IsNullOrWhiteSpace(host)) return [Endpoint(host, port)];
                }
            }
            return RemotePort > 0 && !string.IsNullOrWhiteSpace(server) ? [Endpoint(server, RemotePort)] : [];
        }
        if (Type is not ("http" or "https" or "tcpmux")) return [];
        IReadOnlyList<string> addresses = string.IsNullOrWhiteSpace(reported) ? CustomDomains
            : reported.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return addresses.Distinct(StringComparer.OrdinalIgnoreCase).Select(address => Type == "tcpmux"
            || address.StartsWith($"{Type}://", StringComparison.OrdinalIgnoreCase) ? address : $"{Type}://{address}").ToArray();
    }

    internal static string Endpoint(string host, int port) => host.Contains(':') && !host.StartsWith('[')
        ? $"[{host}]:{port}" : $"{host}:{port}";
}

internal sealed class FrpClientDocument
{
    public string Source { get; }
    public bool IsServerConfig { get; }
    public string Server { get; set; }
    public int Port { get; set; }
    public List<FrpMapping> Mappings { get; } = [];

    public FrpClientDocument(string source)
    {
        Source = source;
        var doc = Parse(source);
        IsServerConfig = doc.KeyValues.Any(k => Key(k.Key) is "bindPort" or "bindAddr" or "proxyBindAddr" or "vhostHTTPPort" or "vhostHTTPSPort");
        Server = ReadString(doc.KeyValues, "serverAddr", "127.0.0.1");
        Port = ReadPort(doc.KeyValues, "serverPort", 7000);
        if (doc.KeyValues.Any(k => Key(k.Key) == "proxies"))
            throw new InvalidDataException("内联 proxies 请使用 TOML 编辑器。 / Edit inline proxies in the TOML editor.");
        FrpMapping? current = null;
        foreach (var t in doc.Tables)
        {
            if (Key(t.Name) != "proxies") continue;
            if (t is TableArraySyntax && t.Name!.DotKeys.ChildrenCount == 0)
            {
                var fields = t.Items;
                current = new FrpMapping { SourceIndex = Mappings.Count, Name = ReadString(fields, "name", ""),
                    Type = ReadString(fields, "type", "tcp"), LocalHost = ReadString(fields, "localIP", "127.0.0.1"),
                    LocalPort = ReadPort(fields, "localPort", 0), RemotePort = ReadPort(fields, "remotePort", 0),
                    Enabled = Find(fields, "enabled")?.Value is not BooleanValueSyntax { Value: false },
                    UsesPlugin = fields.Any(k => Key(k.Key) == "plugin"),
                    CustomDomains = Find(fields, "customDomains")?.Value is ArraySyntax domains
                        ? domains.Items.Select(item => item.Value).OfType<StringValueSyntax>()
                            .Select(value => value.Value ?? "").Where(value => !string.IsNullOrWhiteSpace(value)).ToArray() : [] };
                Mappings.Add(current);
            }
            else if (current != null && t.Name!.DotKeys.FirstOrDefault()?.Key is { } part && KeyPart(part) == "plugin")
                current.UsesPlugin = true;
        }
    }

    public void ValidateMappings()
    {
        if (string.IsNullOrWhiteSpace(Server) || Port is < 1 or > 65535)
            throw new InvalidDataException("请填写有效的 FRP 服务端地址和端口。 / Invalid FRP server address or port.");
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in Mappings)
        {
            if (string.IsNullOrWhiteSpace(row.Name) || !names.Add(row.Name))
                throw new InvalidDataException("映射名称不能为空或重复。 / Mapping names must be nonempty and unique.");
            if (row.PortMapping && (!row.UsesPlugin && (string.IsNullOrWhiteSpace(row.LocalHost) || row.LocalPort is < 1 or > 65535)
                || row.RemotePort is < 0 or > 65535))
                throw new InvalidDataException($"映射端口无效 / Invalid port: {row.Name}");
        }
    }

    public string Render(bool validate = true)
    {
        if (validate) ValidateMappings();
        var doc = Parse(Source);
        Set(doc.KeyValues, "serverAddr", new StringValueSyntax(Server), "127.0.0.1");
        Set(doc.KeyValues, "serverPort", new IntegerValueSyntax(Port), 7000L);
        // A nested [proxies.*] belongs to the most recent [[proxies]], even across unrelated tables.
        var retained = Mappings.Where(r => r.SourceIndex >= 0).ToDictionary(r => r.SourceIndex);
        int index = -1;
        foreach (var table in doc.Tables.ToArray())
        {
            if (Key(table.Name) != "proxies") continue;
            bool root = table is TableArraySyntax && table.Name!.DotKeys.ChildrenCount == 0;
            if (root) index++;
            if (index < 0) continue;
            if (!retained.TryGetValue(index, out var row)) doc.Tables.RemoveChild(table);
            else if (root) WriteRow(table.Items, row);
        }
        foreach (var row in Mappings.Where(r => r.SourceIndex < 0))
        {
            var table = new TableArraySyntax("proxies");
            doc.Tables.Add(table);
            WriteRow(table.Items, row);
        }
        var result = doc.ToString();
        Parse(result);
        if (Source.Length > 0 && !Source.EndsWith('\n') && result.EndsWith('\n'))
            return result.EndsWith("\r\n", StringComparison.Ordinal) ? result[..^2] : result[..^1];
        return result;
    }

    private static void WriteRow(SyntaxList<KeyValueSyntax> fields, FrpMapping row)
    {
        Set(fields, "name", new StringValueSyntax(row.Name));
        Set(fields, "enabled", new BooleanValueSyntax(row.Enabled), true);
        if (!row.PortMapping) return;
        Set(fields, "type", new StringValueSyntax(row.Type), row.SourceIndex < 0 ? null : "tcp");
        if (!row.UsesPlugin)
        {
            Set(fields, "localIP", new StringValueSyntax(row.LocalHost), "127.0.0.1");
            Set(fields, "localPort", new IntegerValueSyntax(row.LocalPort), 0L);
        }
        Set(fields, "remotePort", new IntegerValueSyntax(row.RemotePort), 0L);
    }

    private static DocumentSyntax Parse(string text)
    {
        var doc = SyntaxParser.Parse(text.Length > 0 && !text.EndsWith('\n') ? text + Environment.NewLine : text);
        if (doc.HasErrors) throw new InvalidDataException(doc.Diagnostics.ToString());
        return doc;
    }

    private static string? KeyPart(BareKeyOrStringValueSyntax? part) => part switch
    {
        BareKeySyntax key => key.Key?.Text, StringValueSyntax str => str.Value, _ => null
    };
    private static string? Key(KeySyntax? key) => KeyPart(key?.Key);
    private static KeyValueSyntax? Find(SyntaxList<KeyValueSyntax> fields, string name) =>
        fields.FirstOrDefault(k => k.Key?.DotKeys.ChildrenCount == 0 && Key(k.Key) == name);
    private static string ReadString(SyntaxList<KeyValueSyntax> fields, string key, string fallback) =>
        Find(fields, key)?.Value switch
        {
            null => fallback, StringValueSyntax { Value: { } s } => s, _ => throw RawField(key)
        };
    private static int ReadPort(SyntaxList<KeyValueSyntax> fields, string key, int fallback) =>
        Find(fields, key)?.Value switch
        {
            null => fallback, IntegerValueSyntax { Value: >= 0 and <= 65535 } n => (int)n.Value, _ => throw RawField(key)
        };

    private static InvalidDataException RawField(string key) =>
        new($"请在 TOML 编辑器中修改 {key}。 / Edit {key} in the TOML editor.");

    private static void Set(SyntaxList<KeyValueSyntax> fields, string name, ValueSyntax value, object? fallback = null)
    {
        var field = Find(fields, name);
        static object? Scalar(ValueSyntax? v) => v switch
        {
            StringValueSyntax s => s.Value, BooleanValueSyntax b => b.Value, IntegerValueSyntax n => n.Value, _ => null
        };
        if (Equals(field == null ? fallback : Scalar(field.Value), Scalar(value))) return;
        if (field == null) fields.Add(new KeyValueSyntax(name, value));
        else
        {
            if (value.GetChild(0) is { } token && field.Value?.GetChild(0) is { } old)
            {
                token.LeadingTrivia = old.LeadingTrivia;
                token.TrailingTrivia = old.TrailingTrivia;
                value.LeadingTrivia = field.Value.LeadingTrivia;
                value.TrailingTrivia = field.Value.TrailingTrivia;
            }
            field.Value = value;
        }
    }
}
