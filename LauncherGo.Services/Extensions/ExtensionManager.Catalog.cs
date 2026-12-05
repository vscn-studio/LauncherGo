using System.Net;
using System.Text.Json;
using LauncherGo.PluginSdk;

namespace LauncherGo.Services.Extensions;

public sealed partial class ExtensionManager
{
    private const string CatalogRepository = "https://github.com/vscn-studio/LauncherGo";
    private const string CatalogBranch = "3.0.0";
    private const string CatalogPath = "plugins/catalog.json";
    private static readonly HttpClient CatalogClient = new() { Timeout = TimeSpan.FromSeconds(8), MaxResponseContentBufferSize = 1024 * 1024,
        DefaultRequestHeaders = { { "User-Agent", "LauncherGo" } } };

    internal sealed record CatalogPackage(string Id, string Directory = "", string Repository = "", string Branch = "");
    private sealed record CatalogDocument(string Repository, string Branch, CatalogPackage[] Extensions);

    private static Stream BundledFile(string name) =>
        typeof(ExtensionManager).Assembly.GetManifestResourceStream("LauncherGo.Extensions." + name)
        ?? throw new InvalidDataException(ServiceMessages.Format("ExtensionManagerBundledExtensionCatalogFileNotFound", name));

    public IReadOnlyList<ExtensionCatalogEntry> GetBundledCatalog()
    {
        using var stream = BundledFile("catalog.json");
        var entries = new List<ExtensionCatalogEntry>();
        foreach (var package in ReadCatalog(stream))
        {
            if (package.Repository != CatalogRepository || package.Branch != CatalogBranch) continue;
            using var manifest = typeof(ExtensionManager).Assembly.GetManifestResourceStream(
                $"LauncherGo.Extensions.{Path.GetFileName(package.Directory)}.manifest.json");
            if (manifest != null) entries.Add(CatalogEntry(package, manifest));
        }
        return entries;
    }

    public Task<ExtensionCatalogResult> GetOnlineCatalogAsync(CancellationToken cancellationToken = default) =>
        GetOnlineCatalogAsync(CatalogClient, cancellationToken);

    internal async Task<ExtensionCatalogResult> GetOnlineCatalogAsync(HttpClient client, CancellationToken token)
    {
        IReadOnlyList<CatalogPackage> packages;
        try { packages = await FetchCatalogFileAsync(client, CatalogRepository, CatalogBranch, CatalogPath, ReadCatalog, token).ConfigureAwait(false); }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            using var bundledIndex = BundledFile("catalog.json");
            packages = ReadCatalog(bundledIndex);
        }
        var fallback = GetBundledCatalog().ToDictionary(item => item.Id);
        var results = await Task.WhenAll(packages.Select(async package =>
        {
            try
            {
                string path = package.Directory.Length == 0 ? ManifestFileName : package.Directory + "/" + ManifestFileName;
                var entry = await FetchCatalogFileAsync(client, package.Repository, package.Branch, path, stream => CatalogEntry(package, stream), token).ConfigureAwait(false);
                return (Entry: (ExtensionCatalogEntry?)entry, Online: true);
            }
            catch (Exception ex) when (!token.IsCancellationRequested && IsCatalogReadError(ex))
            {
                var local = fallback.GetValueOrDefault(package.Id);
                if (local?.Repository != package.Repository || local.Branch != package.Branch || local.Directory != package.Directory)
                    local = null;
                return (Entry: local, Online: false);
            }
        })).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        if (results.Length > 0 && results.All(result => !result.Online))
            throw new HttpRequestException(ServiceMessages.Get("ExtensionManagerCouldNotReadTheOnlineExtensionManifest"));
        return new(results.Select(r => r.Entry).OfType<ExtensionCatalogEntry>().ToArray(), results.Any(r => !r.Online));
    }

    private static async Task<T> FetchCatalogFileAsync<T>(HttpClient client, string repository, string branch, string path,
        Func<Stream, T> read, CancellationToken token)
    {
        // A CDN can still return a successful response for an older revision of a moving branch.
        try { return await Read(GitHubFile(repository, branch, path, cdn: false)).ConfigureAwait(false); }
        catch (Exception ex) when (!token.IsCancellationRequested && IsCatalogReadError(ex))
        {
            return await Read(GitHubFile(repository, branch, path, cdn: true)).ConfigureAwait(false);
        }

        async Task<T> Read(Uri url)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.CacheControl = new() { NoCache = true };
            using var response = await client.SendAsync(request, token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            using var content = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            return read(content);
        }
    }

    private static bool IsCatalogReadError(Exception ex) =>
        ex is HttpRequestException or OperationCanceledException or JsonException or InvalidDataException or IOException;

    internal static IReadOnlyList<CatalogPackage> ReadCatalog(Stream stream)
    {
        var catalog = JsonSerializer.Deserialize<CatalogDocument>(stream, JsonOptions);
        if (catalog?.Extensions == null) throw new InvalidDataException(ServiceMessages.Get("ExtensionManagerInvalidExtensionCatalogFormat"));
        var packages = new List<CatalogPackage>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in catalog.Extensions)
        {
            if (item == null || string.IsNullOrEmpty(item.Id) || !IsExtensionId(item.Id) || !ids.Add(item.Id))
                throw new InvalidDataException(ServiceMessages.Get("ExtensionManagerTheCatalogContainsAnInvalidOrDuplicate"));
            if (item.Id.Equals("serverbridge", StringComparison.OrdinalIgnoreCase)) continue;
            string repository = string.IsNullOrWhiteSpace(item.Repository) ? catalog.Repository : item.Repository;
            string branch = string.IsNullOrWhiteSpace(item.Branch) ? catalog.Branch : item.Branch;
            if (!Uri.TryCreate(repository, UriKind.Absolute, out var repo) || repo.Scheme != Uri.UriSchemeHttps ||
                repo.Host != "github.com" || repo.UserInfo.Length != 0 || repo.Query.Length != 0 || repo.Fragment.Length != 0 ||
                repo.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).Length != 2 || string.IsNullOrWhiteSpace(branch))
                throw new InvalidDataException(ServiceMessages.Format("ExtensionManagerExtensionIsMissingAValidGitHubRepository", item.Id));
            string directory = item.Directory ?? "";
            if (directory.Length != 0 && !IsPackageRelativePath(directory))
                throw new InvalidDataException(ServiceMessages.Format("ExtensionManagerExtensionHasAnInvalidRepositorySubdirectory", item.Id));
            packages.Add(item with { Repository = repository, Branch = branch, Directory = directory });
        }
        return packages;
    }

    private static ExtensionCatalogEntry CatalogEntry(CatalogPackage package, Stream stream)
    {
        var manifest = JsonSerializer.Deserialize<ExtensionManifest>(stream, JsonOptions);
        if (manifest == null || manifest.Id != package.Id || string.IsNullOrWhiteSpace(manifest.Name) ||
            string.IsNullOrWhiteSpace(manifest.Version) || manifest.ApiVersion != 1)
            throw new InvalidDataException(ServiceMessages.Format("ExtensionManagerExtensionHasAnInvalidManifest", package.Id));
        Uri? icon = ResolveIcon(manifest.Icon, path => GitHubFile(package.Repository, package.Branch,
            package.Directory.Length == 0 ? path : package.Directory + "/" + path, cdn: true));
        return new() { Id = package.Id, Name = manifest.Name, Description = manifest.Description, Author = manifest.Author,
            Version = manifest.Version, Icon = icon, Repository = package.Repository, Branch = package.Branch, Directory = package.Directory };
    }

    private static Uri GitHubFile(string repository, string branch, string path, bool cdn)
    {
        string repo = GitHubRepositoryPath(repository);
        string file = EscapeRepositoryPath(path);
        string revision = Uri.EscapeDataString(branch);
        return new Uri(cdn ? $"https://cdn.jsdelivr.net/gh{repo}@{revision}/{file}" : $"https://raw.githubusercontent.com{repo}/{revision}/{file}");
    }

    private static string GitHubRepositoryPath(string repository)
    {
        string path = new Uri(repository).AbsolutePath.TrimEnd('/');
        return path.EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? path[..^4] : path;
    }

    private static string EscapeRepositoryPath(string path) => string.Join('/', path.Split('/').Select(Uri.EscapeDataString));

    private static bool IsPackageRelativePath(string path) =>
        !path.Contains('\\') && !path.Contains(':') && path.Split('/').All(part => part is not ("" or "." or "..") &&
            !part.Equals(".git", StringComparison.OrdinalIgnoreCase) && !part.Any(char.IsControl));

    private static Uri? ResolveIcon(string? icon, Func<string, Uri?> relative)
    {
        if (string.IsNullOrWhiteSpace(icon)) return null;
        if (Uri.TryCreate(icon, UriKind.Absolute, out var absolute))
            return absolute.Scheme == Uri.UriSchemeHttps ? absolute : null;
        return IsPackageRelativePath(icon) ? relative(icon) : null;
    }

    private static Uri? InstalledIcon(string manifestPath, string? icon) => ResolveIcon(icon, path =>
    {
        string file = ResolveInside(Path.GetDirectoryName(manifestPath)!, path);
        return File.Exists(file) ? new Uri(file) : null;
    });
}
