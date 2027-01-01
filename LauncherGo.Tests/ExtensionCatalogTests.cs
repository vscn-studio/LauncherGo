using System.Net;
using System.Text;
using System.Text.Json;
using LauncherGo.Services.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ExtensionCatalogTests
{
    [Fact]
    public async Task OnlineCatalogUsesFreshOriginBeforeASuccessfulStaleCdnResponse()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var requested = new List<Uri>();
        using var http = new HttpClient(new Handler(uri =>
        {
            requested.Add(uri);
            bool origin = uri.Host == "raw.githubusercontent.com";
            if (uri.AbsolutePath.EndsWith("/catalog.json"))
                return JsonSerializer.Serialize(new
                {
                    repository = "https://github.com/vscn-studio/LauncherGo", branch = "3.0.0",
                    extensions = new[] { new { id = origin ? "qqbot" : "servermap", directory = "plugins/" + (origin ? "lanchergo-qqbot" : "lanchergo-servermap") } }
                });
            return JsonSerializer.Serialize(new { id = origin ? "qqbot" : "servermap", name = "Test", version = origin ? "3.0.1" : "3.0.0" });
        }));
        var result = await new ExtensionManager(services).GetOnlineCatalogAsync(http, CancellationToken.None);
        Assert.False(result.IsPartial);
        var entry = Assert.Single(result.Entries);
        Assert.Equal("qqbot", entry.Id);
        Assert.Equal("3.0.1", entry.Version);
        Assert.Equal(2, requested.Count);
        Assert.All(requested, uri => Assert.Equal("raw.githubusercontent.com", uri.Host));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UnavailableOrInvalidOriginFallsBackToTheCdn(bool invalidJson)
    {
        const string catalog = """
            {"repository":"https://github.com/vscn-studio/LauncherGo","branch":"3.0.0",
             "extensions":[{"id":"qqbot","directory":"plugins/lanchergo-qqbot"}]}
            """;
        using var services = new ServiceCollection().BuildServiceProvider();
        var requested = new List<Uri>();
        using var http = new HttpClient(new Handler(uri =>
        {
            requested.Add(uri);
            if (uri.Host == "raw.githubusercontent.com") return invalidJson ? "invalid JSON" : null;
            return uri.AbsolutePath.EndsWith("/catalog.json") ? catalog : """{"id":"qqbot","name":"QQ Bot","version":"3.0.1"}""";
        }));
        var result = await new ExtensionManager(services).GetOnlineCatalogAsync(http, CancellationToken.None);
        Assert.False(result.IsPartial);
        Assert.Equal("3.0.1", Assert.Single(result.Entries).Version);
        Assert.Equal(new[] { "raw.githubusercontent.com", "cdn.jsdelivr.net", "raw.githubusercontent.com", "cdn.jsdelivr.net" },
            requested.Select(uri => uri.Host));
    }

    [Fact]
    public async Task MissingOnlineIndexUsesFiveBundledLocationsAndFreshRemoteMetadata()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var manager = new ExtensionManager(services);
        var bundled = manager.GetBundledCatalog();
        Assert.Equal(new[] { "gateway", "mvlmodpack", "qqbot", "serverauth", "servermap" }, bundled.Select(item => item.Id).Order());
        using var http = new HttpClient(new Handler(uri =>
        {
            if (uri.AbsolutePath.EndsWith("/catalog.json")) return null;
            var item = bundled.Single(item => uri.AbsolutePath.EndsWith("/" + item.Directory + "/manifest.json"));
            return JsonSerializer.Serialize(new { id = item.Id, name = item.Name, version = "9.0", icon = "art/logo.png" });
        }));
        var result = await manager.GetOnlineCatalogAsync(http, CancellationToken.None);
        Assert.False(result.IsPartial);
        Assert.All(result.Entries, item =>
        {
            Assert.Equal("9.0", item.Version);
            Assert.Equal($"https://cdn.jsdelivr.net/gh/vscn-studio/LauncherGo@3.0.0/{item.Directory}/art/logo.png", item.Icon!.AbsoluteUri);
        });
    }

    [Fact]
    public async Task ExternalRepositoryCanUseItsRootAndOneUnavailableManifestDoesNotHideTheOthers()
    {
        const string catalog = """
            {"repository":"https://github.com/vscn-studio/LauncherGo","branch":"3.0.0",
             "extensions":[{"id":"other","repository":"https://github.com/example/plugin.git","branch":"main"},
                           {"id":"servermap","directory":"plugins/lanchergo-servermap"}]}
            """;
        using var services = new ServiceCollection().BuildServiceProvider();
        using var http = new HttpClient(new Handler(uri =>
        {
            if (uri.AbsolutePath.EndsWith("/catalog.json")) return catalog;
            if (uri.AbsoluteUri == "https://cdn.jsdelivr.net/gh/example/plugin@main/manifest.json")
                return """{"id":"other","name":"Other","version":"2.1","icon":"../private.png"}""";
            return null;
        }));
        var result = await new ExtensionManager(services).GetOnlineCatalogAsync(http, CancellationToken.None);
        Assert.True(result.IsPartial);
        var external = Assert.Single(result.Entries, item => item.Id == "other");
        Assert.Equal("", external.Directory);
        Assert.Null(external.Icon);
        Assert.Contains(result.Entries, item => item.Id == "servermap");
    }

    [Theory]
    [InlineData("../parent")]
    [InlineData("/absolute")]
    [InlineData(".git/objects")]
    public void CatalogRejectsPathsOutsidePackageDirectories(string directory)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(new { repository = "https://github.com/example/repo", branch = "main",
            extensions = new[] { new { id = "test", directory } } });
        using var stream = new MemoryStream(json);
        Assert.Throws<InvalidDataException>(() => ExtensionManager.ReadCatalog(stream));
    }

    [Fact]
    public void BundledExtensionDetailsOnlyContainFilesFromTheExtensionDirectory()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var manager = new ExtensionManager(services);
        foreach (var entry in manager.GetBundledCatalog())
        {
            var files = manager.GetBundledCatalogFiles(entry);
            Assert.Equal(entry.Directory + "/README.md", files.First().Path);
            Assert.Contains(files, file => file.Path == entry.Directory + "/README_en.md");
            Assert.All(files, file =>
            {
                Assert.StartsWith(entry.Directory + "/", file.Path);
                Assert.False(string.IsNullOrWhiteSpace(file.Text));
            });
            Assert.Empty(manager.GetBundledCatalogFiles(entry with { Branch = "other" }));
        }
    }

    [Theory]
    [InlineData("pkg/module", new[] { "README.md" }, new[] { "README.md" })]
    [InlineData("pkg/module", new[] { "LICENSE.txt", "README.md" }, new[] { "README.md", "LICENSE.txt" })]
    [InlineData("pkg/module", new[] { "LICENSE", "README_en.md", "README_notes.md", "README.md" }, new[] { "README.md", "README_en.md", "LICENSE" })]
    [InlineData("pkg/module", new[] { "manifest.json" }, new string[0])]
    [InlineData("", new[] { "COPYING", "README.md" }, new[] { "README.md", "COPYING" })]
    [InlineData("pkg/module", new[] { "README.md", "NOTICE" }, new[] { "README.md" }, "NOTICE")]
    public async Task CatalogDetailsReadOnlyTheSelectedExtensionDirectory(string directory, string[] packageFiles,
        string[] expectedFiles, string? unavailable = null)
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var manager = new ExtensionManager(services);
        var entry = manager.GetBundledCatalog()[0] with { Repository = "https://github.com/example/docs.git", Directory = directory, Branch = "feature/docs" };
        using var http = new HttpClient(new Handler(uri =>
        {
            if (uri.Host == "api.github.com")
            {
                Assert.Equal("?ref=feature%2Fdocs", uri.Query);
                Assert.Equal("/repos/example/docs/contents/" + directory, uri.AbsolutePath);
                return JsonSerializer.Serialize(packageFiles.Select(name => new { name, type = "file" }));
            }
            if (unavailable != null && uri.AbsolutePath.EndsWith("/" + unavailable)) return null;
            return uri.AbsolutePath;
        }));
        var docs = await manager.GetCatalogDocumentsAsync(entry, http, CancellationToken.None);
        Assert.Equal(unavailable != null, docs.IsPartial);
        Assert.Equal(expectedFiles.Select(name => directory.Length == 0 ? name : directory + "/" + name), docs.Files.Select(file => file.Path));
        Assert.All(docs.Files, file => Assert.EndsWith("/" + file.Path, file.Text));
    }

    private sealed class Handler(Func<Uri, string?> content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (request.RequestUri!.Host is "raw.githubusercontent.com" or "cdn.jsdelivr.net")
                Assert.True(request.Headers.CacheControl?.NoCache);
            string? json = content(request.RequestUri!);
            return Task.FromResult(json == null ? new HttpResponseMessage(HttpStatusCode.NotFound) :
                new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        }
    }
}
