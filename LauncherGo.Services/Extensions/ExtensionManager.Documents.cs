using System.Text.Json;
using System.Text.RegularExpressions;
using LauncherGo.PluginSdk;

namespace LauncherGo.Services.Extensions;

public sealed partial class ExtensionManager
{
    private static readonly Regex DocumentName = new(
        @"^(?:README(?:_en)?|(?:LICEN[CS]E|COPYING|COPYRIGHT|NOTICE|THIRD[-_]PARTY[-_]NOTICES?)(?:-[a-z0-9_-]+)?)(?:\.(?:md|txt|markdown))?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static IEnumerable<string> DocumentPaths(string directory, IEnumerable<string> names) =>
        names.Where(name => DocumentName.IsMatch(name))
            .OrderByDescending(name => name.Equals("README.md", StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(name => name.StartsWith("README", StringComparison.OrdinalIgnoreCase))
            .ThenBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Select(name => directory.Length == 0 ? name : directory + "/" + name);

    public IReadOnlyList<ExtensionCatalogFile> GetBundledCatalogFiles(ExtensionCatalogEntry entry)
    {
        if (!GetBundledCatalog().Any(local => local.Id == entry.Id && local.Repository == entry.Repository &&
                local.Branch == entry.Branch && local.Directory == entry.Directory)) return [];

        var prefix = "LauncherGo.Extensions." + Path.GetFileName(entry.Directory) + ".";
        var assembly = typeof(ExtensionManager).Assembly;
        var names = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal)).Select(name => name[prefix.Length..]);

        return DocumentPaths(entry.Directory, names).Select(path =>
        {
            using var reader = new StreamReader(assembly.GetManifestResourceStream(prefix + Path.GetFileName(path))!);
            return new ExtensionCatalogFile(path, reader.ReadToEnd());
        }).ToArray();
    }

    public Task<ExtensionCatalogDocuments> GetCatalogDocumentsAsync(ExtensionCatalogEntry entry, CancellationToken cancellationToken = default) =>
        GetCatalogDocumentsAsync(entry, CatalogClient, cancellationToken);

    internal async Task<ExtensionCatalogDocuments> GetCatalogDocumentsAsync(ExtensionCatalogEntry entry, HttpClient client, CancellationToken token)
    {
        string url = $"https://api.github.com/repos{GitHubRepositoryPath(entry.Repository)}/contents/{EscapeRepositoryPath(entry.Directory)}?ref={Uri.EscapeDataString(entry.Branch)}";
        using var response = await client.GetAsync(url, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var listing = await JsonDocument.ParseAsync(stream, cancellationToken: token).ConfigureAwait(false);
        var names = listing.RootElement.EnumerateArray().Where(item => item.GetProperty("type").GetString() == "file")
            .Select(item => item.GetProperty("name").GetString()).OfType<string>();

        var files = await Task.WhenAll(DocumentPaths(entry.Directory, names).Select(async path =>
        {
            try
            {
                var text = await FetchCatalogFileAsync(client, entry.Repository, entry.Branch, path, stream =>
                {
                    using var reader = new StreamReader(stream);
                    return reader.ReadToEnd();
                }, token).ConfigureAwait(false);
                return new ExtensionCatalogFile(path, text);
            }
            catch (Exception ex) when (!token.IsCancellationRequested && IsCatalogReadError(ex)) { return null; }
        })).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        return new(files.OfType<ExtensionCatalogFile>().ToArray(), files.Any(file => file is null));
    }
}
