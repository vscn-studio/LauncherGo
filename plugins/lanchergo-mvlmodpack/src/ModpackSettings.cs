using System.Text.Json.Serialization;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.MvlModpack;

internal sealed record ModpackSettings(bool Enabled = false, int Port = 42422, string Host = "127.0.0.1")
{
    public string? ModpackId { get; init; }
    public string? ModpackName { get; init; }
    public string? ModpackIcon { get; init; }
    public string? ModpackSummary { get; init; }
    public string? ModpackDescription { get; init; }
    public string[]? ModpackAuthors { get; init; }
    public string[]? ModpackTags { get; init; }
    public string? ModpackWebsite { get; init; }

    [JsonIgnore] public string ManifestUrl => new UriBuilder(Uri.UriSchemeHttp, Host, Port, ModpackEndpoint.Path).Uri.AbsoluteUri;
    [JsonIgnore] public string ImportUrl => "mvl://modpack/v1/import?url=" + Uri.EscapeDataString(ManifestUrl);

    public ModpackSettings Validated()
    {
        if (Port is < 1 or > 65535)
            throw new InvalidDataException(L("端口范围为 1 到 65535。", "Enter a port between 1 and 65535."));
        if (Uri.CheckHostName(Host) == UriHostNameType.Unknown)
            throw new InvalidDataException(L("请填写域名或 IP 地址。", "Enter a domain name or IP address."));

        var id = Optional(ModpackId)?.ToLowerInvariant();
        if (id != null && !ModpackManifest.IsValidModId(id) && !id.All(char.IsAsciiDigit))
            throw new InvalidDataException(L("整合包 ID 请使用纯数字，或以英文字母开头且仅含英文字母和数字。",
                "Use digits only, or start with a letter and use only English letters and digits for the pack ID."));

        return this with
        {
            ModpackId = id,
            ModpackName = Optional(ModpackName),
            ModpackIcon = WebUrl(ModpackIcon, L("整合包图标", "Pack icon")),
            ModpackSummary = Optional(ModpackSummary),
            ModpackDescription = Optional(ModpackDescription)?.ReplaceLineEndings("\n"),
            ModpackWebsite = WebUrl(ModpackWebsite, L("整合包官网", "Pack website"))
        };
    }

    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? WebUrl(string? value, string label)
    {
        var url = Optional(value);
        if (url == null) return null;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.UserInfo.Length != 0)
            throw new InvalidDataException(label + L("请填写有效的 HTTP 或 HTTPS 链接。", " requires a valid HTTP or HTTPS URL."));
        return url;
    }
}
