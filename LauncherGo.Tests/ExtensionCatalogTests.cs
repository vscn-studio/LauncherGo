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
    public async Task MissingOnlineIndexUsesFiveBundledLocationsAndFreshRemoteMetadata()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var manager = new ExtensionManager(services);
        var bundled = manager.GetBundledCatalog();
        Assert.Equal(new[] { "gateway", "qqbot", "serverauth", "serverbridge", "servermap" }, bundled.Select(item => item.Id).Order());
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

    private sealed class Handler(Func<Uri, string?> content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string? json = content(request.RequestUri!);
            return Task.FromResult(json == null ? new HttpResponseMessage(HttpStatusCode.NotFound) :
                new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        }
    }
}
