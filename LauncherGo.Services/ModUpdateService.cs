using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services;

/// <summary>
///     Reads release information from mods.vintagestory.at/api/mod/{modid}.
///     Releases are selected by semantic version; the API may return a newer
///     compatibility upload for an older game version after the newest release.
/// </summary>
public sealed class ModUpdateService : IModUpdateService
{
    private static readonly HttpClient SharedHttpClient = CreateHttpClient();

    public Task<ModUpdateCheckResult> CheckAsync(ModEntry mod, CancellationToken cancellationToken = default) =>
        CheckInstalledAsync(mod, false, cancellationToken);

    public Task<ModUpdateCheckResult> CheckLatestAsync(ModEntry mod, CancellationToken token = default) =>
        CheckInstalledAsync(mod, true, token);

    private static async Task<ModUpdateCheckResult> CheckInstalledAsync(ModEntry mod, bool latestOnly, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(mod);
        if (string.IsNullOrWhiteSpace(mod.ModId))
            throw new InvalidOperationException(ServiceMessages.Get("ModUpdateModIDIsEmpty"));
        if (string.IsNullOrWhiteSpace(mod.Version) ||
            mod.Version.Equals("unknown", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(ServiceMessages.Get("ModUpdateInvalidInstalledModVersion"));
        }

        using var document = await GetDocumentAsync(mod.ModId, cancellationToken).ConfigureAwait(false);
        return ParseResponse(mod, document.RootElement, latestOnly);
    }

    public async Task<IReadOnlyList<ModRelease>> GetReleasesAsync(string modId, CancellationToken token = default)
    {
        using var document = await GetDocumentAsync(modId, token).ConfigureAwait(false);
        return ReadReleases(document.RootElement, null, out _);
    }

    private static async Task<JsonDocument> GetDocumentAsync(string modId, CancellationToken cancellationToken)
    {
        var url = $"https://mods.vintagestory.at/api/mod/{Uri.EscapeDataString(modId.Trim())}";
        using var response = await SharedHttpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    private static ModRelease[] ReadReleases(JsonElement root, string? installedVersion, out JsonElement modElement, bool latestOnly = false)
    {
        if (!IsSuccessfulResponse(root) || !root.TryGetProperty("mod", out modElement) ||
            modElement.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException(ServiceMessages.Get("ModUpdateTheModDatabaseDidNotReturnValid"));
        }

        if (!modElement.TryGetProperty("releases", out var releasesElement) ||
            releasesElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException(ServiceMessages.Get("ModUpdateTheModDatabaseDidNotReturnVersion"));
        }

        var ordered = OrderedReleases(releasesElement.EnumerateArray());
        var releases = (latestOnly ? ordered.Take(1) : ordered)
            .Select(r => new ModRelease(GetString(r, "filename"), GetString(r, "modversion"),
                ResolveDownloadUrl(r), FormatDate(GetString(r, "created")))
            {
                IsInstalledVersion = installedVersion != null && CompareVersions(GetString(r, "modversion"), installedVersion) == 0,
                Changelog = latestOnly ? string.Empty : NormalizeChangelog(GetString(r, "changelog")),
                GameVersions = latestOnly ? [] : ReadGameVersions(r)
            }).ToArray();
        if (releases.Length == 0)
            throw new InvalidOperationException(ServiceMessages.Get("ModUpdateTheModDatabaseDidNotReturnAny"));

        return releases;
    }

    internal static ModUpdateCheckResult ParseResponse(ModEntry mod, JsonElement root, bool latestOnly = false)
    {
        var releases = ReadReleases(root, mod.Version, out var modElement, latestOnly);
        var latest = releases[0];
        return new ModUpdateCheckResult
        {
            ModId = mod.ModId,
            CurrentVersion = mod.Version,
            LatestVersion = latest.Version,
            IsUpdateAvailable = CompareVersions(mod.Version, latest.Version) < 0,
            ReleaseDate = latest.Created,
            Changelog = latest.Changelog,
            HomepageUrl = BuildHomepage(modElement),
            DownloadUrl = latest.DownloadUrl,
            Releases = releases
        };
    }

    private static string[] ReadGameVersions(JsonElement release)
    {
        if (!release.TryGetProperty("tags", out var tags) || tags.ValueKind != JsonValueKind.Array) return [];
        return tags.EnumerateArray().Where(tag => tag.ValueKind == JsonValueKind.String)
            .Select(tag => tag.GetString()!.Trim()).Where(tag => tag.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    internal static int CompareVersions(string left, string right)
    {
        var leftParsed = ParseVersion(left);
        var rightParsed = ParseVersion(right);
        if (leftParsed is not null && rightParsed is not null)
            return CompareVersionParts(leftParsed.Value, rightParsed.Value);

        return string.Compare(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    internal static JsonElement SelectLatestRelease(IEnumerable<JsonElement> releases) => OrderedReleases(releases).FirstOrDefault();

    private static IEnumerable<JsonElement> OrderedReleases(IEnumerable<JsonElement> releases)
    {
        var versionComparer = Comparer<string>.Create(CompareVersions);
        return releases
            .Where(static item => item.ValueKind == JsonValueKind.Object &&
                                  GetString(item, "modversion").Length > 0)
            .OrderByDescending(static item => GetString(item, "modversion"), versionComparer)
            .ThenByDescending(static item => ParseDate(GetString(item, "created")));
    }

    private static bool IsSuccessfulResponse(JsonElement root)
    {
        if (!root.TryGetProperty("statuscode", out var status))
            return false;

        return (status.ValueKind == JsonValueKind.Number && status.TryGetInt32(out var code) && code == 200) ||
               (status.ValueKind == JsonValueKind.String && status.GetString()?.Trim() == "200");
    }

    private static string BuildHomepage(JsonElement mod)
    {
        var alias = GetString(mod, "urlalias");
        if (!string.IsNullOrWhiteSpace(alias))
            return $"https://mods.vintagestory.at/{alias.Trim().Trim('/')}";

        var homepage = GetString(mod, "homepageurl");
        if (!string.IsNullOrWhiteSpace(homepage))
            return homepage;

        if (mod.TryGetProperty("modid", out var modId) && modId.ValueKind == JsonValueKind.Number &&
            modId.TryGetInt32(out var numericId) && numericId > 0)
        {
            return $"https://mods.vintagestory.at/show/mod/{numericId}";
        }

        return string.Empty;
    }

    private static string ResolveDownloadUrl(JsonElement release)
    {
        var value = GetString(release, "mainfile");
        if (value.Contains("/download//", StringComparison.Ordinal) &&
            release.TryGetProperty("fileid", out var fileIdValue) &&
            fileIdValue.TryGetInt64(out var fileId) && fileId > 0)
        {
            var fileName = GetString(release, "filename");
            if (fileName.Length > 0)
                return $"https://mods.vintagestory.at/download/{fileId}/{Uri.EscapeDataString(fileName)}";
        }

        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            if (!Uri.TryCreate(new Uri("https://mods.vintagestory.at/"), value.Trim(), out uri))
                return value;
        }

        return uri.AbsoluteUri;
    }

    private static string GetString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()?.Trim() ?? string.Empty
            : string.Empty;
    }

    private static DateTimeOffset ParseDate(string value)
    {
        return DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var parsed)
            ? parsed
            : DateTimeOffset.MinValue;
    }

    private static string FormatDate(string value)
    {
        var parsed = ParseDate(value);
        return parsed == DateTimeOffset.MinValue
            ? value
            : parsed.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private static string NormalizeChangelog(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var text = WebUtility.HtmlDecode(value);
        text = Regex.Replace(text, @"<\s*br\s*/?\s*>", "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"<\s*/?\s*(?:li|p|div|h[1-6])\s*>", "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"<[^>]+>", string.Empty);
        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
    }

    private static (int[] Core, (int Kind, object Value)[]? PreRelease)? ParseVersion(string value)
    {
        value = value.Trim();
        if (value.StartsWith('v') || value.StartsWith('V'))
            value = value[1..];

        var match = Regex.Match(value, @"^(\d+(?:\.\d+)*)(?:-([0-9A-Za-z.-]+))?(?:\+.*)?$");
        if (!match.Success)
            return null;

        var core = match.Groups[1].Value.Split('.').Select(int.Parse).ToArray();
        var pre = match.Groups[2].Success
            ? match.Groups[2].Value.Split('.').Select(part =>
                int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                    ? (0, (object)number)
                    : (1, (object)part.ToLowerInvariant())).ToArray()
            : null;
        return (core, pre);
    }

    private static int CompareVersionParts(
        (int[] Core, (int Kind, object Value)[]? PreRelease) left,
        (int[] Core, (int Kind, object Value)[]? PreRelease) right)
    {
        var length = Math.Max(left.Core.Length, right.Core.Length);
        for (var index = 0; index < length; index++)
        {
            var leftPart = index < left.Core.Length ? left.Core[index] : 0;
            var rightPart = index < right.Core.Length ? right.Core[index] : 0;
            if (leftPart != rightPart)
                return leftPart.CompareTo(rightPart);
        }

        if (left.PreRelease is null && right.PreRelease is null) return 0;
        if (left.PreRelease is null) return 1;
        if (right.PreRelease is null) return -1;

        for (var index = 0; index < Math.Min(left.PreRelease.Length, right.PreRelease.Length); index++)
        {
            var leftPart = left.PreRelease[index];
            var rightPart = right.PreRelease[index];
            if (leftPart.Kind != rightPart.Kind)
                return leftPart.Kind.CompareTo(rightPart.Kind);

            var comparison = leftPart.Kind == 0
                ? ((int)leftPart.Value).CompareTo((int)rightPart.Value)
                : string.Compare((string)leftPart.Value, (string)rightPart.Value, StringComparison.Ordinal);
            if (comparison != 0)
                return comparison;
        }

        return left.PreRelease.Length.CompareTo(right.PreRelease.Length);
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient(new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All, MaxConnectionsPerServer = 6
        }) { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("LauncherGo/1.0");
        return client;
    }
}
