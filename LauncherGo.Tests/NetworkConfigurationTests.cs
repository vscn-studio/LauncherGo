using LauncherGo.Services;
using LauncherGo.Ui.Configuration;
using Xunit;

namespace LauncherGo.Tests;

public class NetworkConfigurationTests
{
    private const string Config = """
        # deploy with include files
        "serverAddr" = '127.0.0.1' # primary
        includes = ["./conf.d/*.toml"]
        [[ "proxies" ]]
        name = "game"
        type = 'udp'
        localPort = 42_420 # local
        remotePort = 42421
        [[proxies]]
        name = "with-plugin"
        remotePort = 42422
        [transport]
        protocol = "quic"
        [proxies.plugin]
        type = "http_proxy"
        [[proxies]]
        name = "web"
        type = "http"
        customDomains = ["example.test"]
        """;

    [Theory]
    [InlineData("")]
    [InlineData("serverPort=7000")]
    [InlineData("# comment only")]
    [InlineData("# comment only\n")]
    [InlineData(Config)]
    public void UntouchedFrpConfigRoundTripsExactly(string text)
    {
        Assert.Equal(text, new FrpClientDocument(text).Render());
    }

    [Fact]
    public void EditingMappingsPreservesUnrelatedTablesAndComments()
    {
        var doc = new FrpClientDocument(Config);
        Assert.True(doc.Mappings[1].UsesPlugin);
        doc.Server = "frps.example.test";
        doc.Port = 7070;
        doc.Mappings[0].LocalPort = 10000;
        doc.Mappings[0].Enabled = false;
        doc.Mappings.RemoveAt(1);
        doc.Mappings.Add(new() { Name = "new", RemotePort = 44321 });
        var output = doc.Render();
        Assert.Contains("# primary", output);
        Assert.Contains("# local", output);
        Assert.Contains("includes = [\"./conf.d/*.toml\"]", output);
        Assert.Contains("[transport]", output);
        Assert.Contains("customDomains = [\"example.test\"]", output);
        Assert.DoesNotContain("proxies.plugin", output);
        var parsed = new FrpClientDocument(output);
        Assert.Equal("frps.example.test", parsed.Server);
        Assert.Equal(7070, parsed.Port);
        Assert.Equal(["game", "web", "new"], parsed.Mappings.Select(r => r.Name));
        Assert.False(parsed.Mappings[0].Enabled);
        Assert.Equal(10000, parsed.Mappings[0].LocalPort);
        Assert.Equal(44321, parsed.Mappings[2].RemotePort);
        Assert.Equal(output, parsed.Render());
    }

    [Fact]
    public void InvalidTableDraftCanBeOpenedForRawEditing()
    {
        var doc = new FrpClientDocument(Config);
        doc.Mappings[0].Name = "";
        Assert.Throws<InvalidDataException>(() => doc.Render());
        Assert.Equal("", new FrpClientDocument(doc.Render(validate: false)).Mappings[0].Name);
        Assert.Throws<InvalidDataException>(() => new FrpClientDocument("[[proxies]"));
        Assert.Throws<InvalidDataException>(() => new FrpClientDocument("proxies = [{name='advanced'}]"));
    }

    [Fact]
    public async Task EasyTierReadsOldPeersAndOnlyStartsEnabledEntries()
    {
        var peers = EasyTierPeer.Read("tcp://local:1;udp://local:2\n# note");
        peers[0].Enabled = false;
        peers.Add(new EasyTierPeer { Enabled = false, Address = "https://example.test/peers.json" });
        var saved = EasyTierPeer.Write(peers);
        var restored = EasyTierPeer.Read(saved);
        Assert.False(restored[0].Enabled);
        Assert.True(restored[2].IsComment);
        Assert.Equal(saved, EasyTierPeer.Write(restored));
        Assert.Equal(["udp://local:2"], await EasyTierPeerNodeResolver.ResolveAsync(saved, default));
        restored[0].Enabled = true;
        Assert.Equal(["tcp://local:1", "udp://local:2"], await EasyTierPeerNodeResolver.ResolveAsync(EasyTierPeer.Write(restored), default));
    }
}
