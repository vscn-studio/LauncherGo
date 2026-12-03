using System.Net;
using LauncherGo.Gateway.Configuration;

namespace LauncherGo.Gateway.Services;

internal static class GatewayAccessRules
{
    public static bool Allow(IPAddress address, GatewaySettings settings)
    {
        var blocked = ParseRules(settings.BlockListText);
        if (blocked.Any(rule => Matches(address, rule))) return false;
        var allowed = ParseRules(settings.AllowListText);
        return allowed.Count == 0 || allowed.Any(rule => Matches(address, rule));
    }

    private static List<(IPAddress Address, int Prefix)> ParseRules(string text) => text.Split(['\n', '\r', ',', '，', ';', '；'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(token =>
    {
        var parts = token.Split('/', 2);
        if (!IPAddress.TryParse(parts[0], out var address)) return (IPAddress.None, -1);
        var maxPrefix = address.GetAddressBytes().Length * 8;
        var prefix = parts.Length == 1 ? maxPrefix : int.TryParse(parts[1], out var value) ? value : -1;
        if (prefix < 0 || prefix > maxPrefix) return (IPAddress.None, -1);
        return (address, prefix);
    }).Where(x => x.Item2 >= 0).ToList();

    private static bool Matches(IPAddress address, (IPAddress Address, int Prefix) rule)
    {
        var left = address.GetAddressBytes();
        var right = rule.Address.GetAddressBytes();
        if (left.Length != right.Length) return false;
        var bytes = rule.Prefix / 8;
        var bits = rule.Prefix % 8;
        for (var index = 0; index < bytes; index++) if (left[index] != right[index]) return false;
        return bits == 0 || (left[bytes] & (byte)(0xff << (8 - bits))) == (right[bytes] & (byte)(0xff << (8 - bits)));
    }
}
