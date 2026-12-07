using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using Tomlyn.Parsing;
using Tomlyn.Syntax;

namespace LauncherGo.Services;

internal static class FrpClientStatusPort
{
    public static void EnsureEnabled(string path)
    {
        if (!File.Exists(path)) return;
        bool alreadyEnabled = false;
        try
        {
            var target = File.ResolveLinkTarget(path, returnFinalTarget: true)?.FullName ?? path;
            ServerConfigFileIO.UpdateTextFile(target, source =>
            {
                var secured = Enable(source, out alreadyEnabled);
                if (secured != null && File.GetAttributes(target).HasFlag(FileAttributes.ReadOnly))
                    throw new UnauthorizedAccessException();
                return secured;
            }, ConfigFilePermissions.OwnerOnly);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SocketException)
        {
            if (alreadyEnabled) throw new InvalidOperationException(ServiceMessages.Get("FrpAdminPasswordRequired"), ex);
            Trace.TraceWarning("Could not enable the frpc status port in {0}: {1}", path, ex.Message);
        }
    }

    private static string? Enable(string source, out bool alreadyEnabled)
    {
        alreadyEnabled = false;
        var doc = SyntaxParser.Parse(source, validate: true);
        if (doc.HasErrors || doc.Tables.Any(t => IsKey(t.Name, "common"))) return null;
        if (doc.KeyValues.Any(k => Part(k.Key?.Key) is "bindPort" or "bindAddr" or "proxyBindAddr" or "vhostHTTPPort" or "vhostHTTPSPort"))
            return null;
        var table = doc.Tables.FirstOrDefault(t => IsKey(t.Name, "webServer"));
        var root = Find(doc.KeyValues, "webServer");
        var inline = root?.Value as InlineTableSyntax;
        if ((root != null && inline == null) || table is TableArraySyntax) return null;

        ValueSyntax? Setting(string name)
        {
            if (inline != null) return Find(inline.Items.Select(item => item.KeyValue), name)?.Value;
            if (table != null) return Find(table.Items, name)?.Value;
            return Find(doc.KeyValues, "webServer", name)?.Value;
        }

        var port = Setting("port");
        if (port != null && port is not IntegerValueSyntax { Value: >= 0 and <= 65535 }) return null;
        alreadyEnabled = port is IntegerValueSyntax { Value: > 0 };
        var password = Setting("password") as StringValueSyntax;
        bool needsPassword = string.IsNullOrWhiteSpace(password?.Value);
        if (alreadyEnabled && !needsPassword) return null;

        // The frpc admin API also allows reloading and stopping the client.
        var address = IPAddress.Loopback;
        var host = Setting("addr") as StringValueSyntax;
        if (host?.Value is { Length: > 0 } name && !name.Equals("localhost", StringComparison.OrdinalIgnoreCase))
        {
            if (!IPAddress.TryParse(name, out var ip) || !IPAddress.IsLoopback(ip))
            {
                if (alreadyEnabled) throw new InvalidOperationException(ServiceMessages.Get("FrpAdminPasswordRequired"));
                return null;
            }
            address = ip;
        }
        var user = Setting("user") as StringValueSyntax;
        if (Setting("addr") != host || Setting("password") != password || Setting("user") != user) return null;
        // A template can render an empty credential. pprof handlers bypass frpc's authentication middleware.
        if (!alreadyEnabled && (password?.Value?.Contains("{{") == true || user?.Value?.Contains("{{") == true ||
            Setting("pprofEnable") is not (null or BooleanValueSyntax { Value: false }))) return null;

        var edits = new List<(int Offset, int Length, string Text)>();
        var missing = new List<string>();
        void Set(string key, string literal)
        {
            if (Setting(key) is { } value) edits.Add((value.Span.Offset, value.Span.Length, literal));
            else missing.Add($"{(inline == null && table == null ? "webServer." : "")}{key} = {literal}");
        }
        if (!alreadyEnabled)
        {
            using var listener = new TcpListener(address, 0);
            listener.Start();
            Set("port", ((IPEndPoint)listener.LocalEndpoint).Port.ToString(CultureInfo.InvariantCulture));
        }
        if (host?.Value != address.ToString()) Set("addr", $"\"{address}\"");
        if (string.IsNullOrWhiteSpace(user?.Value)) Set("user", "\"launchergo\"");
        if (needsPassword) Set("password", $"\"{Convert.ToHexString(RandomNumberGenerator.GetBytes(32))}\"");

        if (missing.Count > 0)
        {
            if (inline != null)
                edits.Add((inline.OpenBrace!.Span.Offset + 1, 0, " " + string.Join(", ", missing) + (inline.Items.ChildrenCount == 0 ? " " : ",")));
            else
            {
                var newline = source.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
                var fields = string.Join(newline, missing);
                int end = table == null ? 0 : source.IndexOf('\n', table.CloseBracket!.Span.Offset) + 1;
                if (table != null && end == 0) edits.Add((source.Length, 0, newline + fields));
                else edits.Add((end, 0, fields + newline));
            }
        }
        foreach (var edit in edits.OrderByDescending(e => e.Offset))
            source = source.Remove(edit.Offset, edit.Length).Insert(edit.Offset, edit.Text);
        return source;
    }

    private static KeyValueSyntax? Find(IEnumerable<KeyValueSyntax?> fields, string first, string? second = null) =>
        fields.FirstOrDefault(field => IsKey(field?.Key, first, second));

    private static bool IsKey(KeySyntax? key, string first, string? second = null) =>
        key != null && Part(key.Key) == first && (second == null ? key.DotKeys.ChildrenCount == 0
            : key.DotKeys.ChildrenCount == 1 && Part(key.DotKeys.First().Key) == second);

    private static string? Part(BareKeyOrStringValueSyntax? key) => key switch
    {
        BareKeySyntax bare => bare.Key?.Text,
        StringValueSyntax quoted => quoted.Value,
        _ => null
    };
}
