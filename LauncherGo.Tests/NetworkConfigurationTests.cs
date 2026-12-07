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
        Assert.Equal(42421, doc.Mappings[0].RemotePort);
        Assert.Equal(42422, doc.Mappings[1].RemotePort);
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
    public void ServerAssignedPortsHaveNoInventedPublicEndpointAndRemainAbsentWhenEdited()
    {
        const string config = """
            serverAddr = "frp.example.test"
            serverPort = 8989
            metadatas.id = "example"
            transport.heartbeatInterval = 120

            [[proxies]]
            name = "game-tcp"
            type = "tcp"
            localIP = "127.0.0.1"
            localPort = 42421

            [[proxies]]
            name = "game-udp"
            type = "udp"
            localIP = "127.0.0.1"
            localPort = 42421
            """;
        var doc = new FrpClientDocument(config);
        Assert.Equal(config, doc.Render());
        Assert.All(doc.Mappings, mapping =>
        {
            Assert.Equal(0, mapping.RemotePort);
            Assert.Equal("127.0.0.1:42421", mapping.LocalService);
            Assert.Empty(mapping.PublicConnections(doc.Server));
        });
        doc.Mappings[0].LocalPort = 42422;
        var output = doc.Render();
        Assert.DoesNotContain("remotePort", output);
        Assert.Contains("metadatas.id = \"example\"", output);
        Assert.Contains("transport.heartbeatInterval = 120", output);
        Assert.Equal("127.0.0.1:42422", new FrpClientDocument(output).Mappings[0].LocalService);
    }

    [Theory]
    [InlineData("tcp", "127.0.0.1", "frp.example.test", "127.0.0.1:42421", "frp.example.test:54321")]
    [InlineData("udp", "::1", "2001:db8::1", "[::1]:42421", "[2001:db8::1]:54321")]
    [InlineData("tcp", "[::1]", "[2001:db8::1]", "[::1]:42421", "[2001:db8::1]:54321")]
    public void ConnectionAddressesUseLocalAndRemotePortsSeparately(string protocol, string local, string server, string expectedLocal, string expectedPublic)
    {
        var mapping = new FrpMapping { Name = "game", Type = protocol, LocalHost = local, LocalPort = 42421, RemotePort = 54321 };
        Assert.Equal(expectedLocal, mapping.LocalService);
        Assert.Equal([expectedPublic], mapping.PublicConnections(server));
        Assert.Empty(mapping.PublicConnections(""));
        mapping.RemotePort = 0;
        Assert.Empty(mapping.PublicConnections(server));
    }

    [Fact]
    public void HttpConnectionsUseCustomDomainsAndPluginsHaveNoLocalSocket()
    {
        var doc = new FrpClientDocument(Config);
        Assert.Empty(doc.Mappings[1].LocalService);
        Assert.Equal(["http://example.test"], doc.Mappings[2].PublicConnections(doc.Server));
        Assert.Equal(Config, doc.Render());
    }

    [Theory]
    [InlineData("tcp", "frp.example.test", ":54321", "frp.example.test:54321")]
    [InlineData("udp", "frp.example.test", "other.example.test:40001", "other.example.test:40001")]
    [InlineData("tcp", "2001:db8::1", "2001:db8::1:38000", "[2001:db8::1]:38000")]
    [InlineData("udp", "::1", "[::1]:38000", "[::1]:38000")]
    [InlineData("http", "relay.test", "site.test:8080,other.test:8080", "http://site.test:8080\nhttp://other.test:8080")]
    [InlineData("https", "relay.test", "site.test,site.test", "https://site.test")]
    [InlineData("tcp", "relay.test", "relay.test", "")]
    [InlineData("tcp", "::1", "::1", "")]
    [InlineData("udp", "relay.test", ":0", "")]
    public void RunningMappingsUseTheReportedPublicAddress(string type, string server, string reported, string expected)
    {
        var mapping = new FrpMapping { Type = type, RemotePort = 0 };
        Assert.Equal(expected, string.Join('\n', mapping.PublicConnections(server, reported)));
        Assert.Equal(0, mapping.RemotePort);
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
