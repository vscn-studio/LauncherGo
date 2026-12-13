using System.Text.RegularExpressions;
using LauncherGo.Abstractions.Services;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

internal static class ServerPackageDownloads
{
    internal static readonly Regex FilePattern = new(
        @"^vs_server_(?<platform>[a-z0-9-]+)_(?<version>\d+(?:\.\d+)+(?:[-+][a-z0-9.-]+)?)\.(?:zip|tar\.gz)\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal static bool IsCompatible(string fileName) =>
        FilePattern.Match(fileName) is { Success: true } match &&
        ServerDownloadEntry.IsCurrentPlatform(match.Groups["platform"].Value);

    internal static async Task DownloadAsync(IServerPackageService service, ILocalizationService localization,
        ServerDownloadEntry entry, string root, CancellationToken token, IProgress<double>? progress = null,
        IProgress<DownloadProgress>? transfer = null)
    {
        if (!IsCompatible(entry.FileName))
            throw new InvalidDataException(localization["VersionsTheCatalogReturnedAnInvalidServerFilename"]);

        Directory.CreateDirectory(root);
        var partial = Path.Combine(root, Guid.NewGuid().ToString("N") + ".part");
        try
        {
            await service.DownloadByCdnAsync(entry.CdnUrl, partial, progress, token, transfer);
            token.ThrowIfCancellationRequested();
            File.Move(partial, Path.Combine(root, entry.FileName), overwrite: true);
        }
        finally { File.Delete(partial); }
    }
}
