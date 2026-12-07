using System.Net;
using System.Net.Sockets;
using LauncherGo.Ui.Configuration;
using LauncherGo.Ui.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Xunit;

namespace LauncherGo.Tests;

public sealed class FrpConnectionProbeTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OneAuthenticatedRequestReturnsStatusesForAllMappings(bool tableSyntax)
    {
        using var game = new TcpListener(IPAddress.Loopback, 0);
        using var unreachable = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        game.Start();
        unreachable.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var api = builder.Build();
        int requests = 0;
        string body = $$"""
            {"tcp":[{"name":"user.game","status":"running","remote_addr":"{{game.LocalEndpoint}}"},
                    {"name":"blocked","status":"running","remote_addr":"{{unreachable.LocalEndPoint}}"},
                    {"name":"broken","status":"start error","err":"port already used"}],
             "udp":[{"name":"health","status":"check failed"}]}
            """;
        api.MapGet("/api/status", (HttpRequest request) =>
        {
            Interlocked.Increment(ref requests);
            return request.Headers.Authorization == "Basic dTpw" ? Results.Text(body, "application/json") : Results.Unauthorized();
        });
        await api.StartAsync();
        var port = new Uri(api.Urls.Single()).Port;
        var web = tableSyntax ? $"[webServer]\naddr='0.0.0.0'\nport={port}\nuser='u'\npassword='p'\n" :
            $"webServer.addr='127.0.0.1'\nwebServer.port={port}\nwebServer.user='u'\nwebServer.password='p'\n";
        var config = new FrpClientDocument("user='user'\n" + web + """
            [[proxies]]
            name='game'
            [[proxies]]
            name='broken'
            [[proxies]]
            name='health'
            type='udp'
            [[proxies]]
            name='missing'
            [[proxies]]
            name='blocked'
            """);
        var probe = new FrpConnectionProbe(config);
        var readings = await probe.CheckAsync(config.Mappings, default);
        Assert.Equal(1, requests);
        Assert.Equal(FrpConnectionState.Running, readings[0].State);
        Assert.Equal(game.LocalEndpoint.ToString(), readings[0].Address);
        AssertMeasurement(readings[0], FrpLatencyTarget.PublicTcp, game.LocalEndpoint, reachable: true);
        Assert.True(game.Pending());
        Assert.Equal(new(FrpConnectionState.StartError, Detail: "port already used"), readings[1]);
        Assert.Equal(new(FrpConnectionState.HealthCheckFailed), readings[2]);
        Assert.Equal(new(FrpConnectionState.NotReported), readings[3]);
        Assert.Equal(FrpConnectionState.Running, readings[4].State);
        AssertMeasurement(readings[4], FrpLatencyTarget.PublicTcp, unreachable.LocalEndPoint!, reachable: false);

        body = "{}";
        Assert.All(await probe.CheckAsync(config.Mappings, default), r => Assert.Equal(FrpConnectionState.NotReported, r.State));
        body = "invalid response";
        Assert.All(await probe.CheckAsync(config.Mappings, default), r => Assert.Equal(FrpConnectionState.ApiUnavailable, r.State));
        var badCredentials = new FrpClientDocument(config.Source.Replace("password='p'", "password='other'"));
        var denied = await new FrpConnectionProbe(badCredentials).CheckAsync(badCredentials.Mappings, default);
        Assert.All(denied, r => { Assert.Equal(FrpConnectionState.ApiUnavailable, r.State); Assert.Contains("401", r.Detail); });
    }

    [Theory]
    [InlineData("{{ .Envs.ADMIN_ADDR }}")]
    [InlineData("192.0.2.5")]
    [InlineData("relay.test")]
    public async Task CredentialsAreOnlySentToLoopback(string addr)
    {
        var doc = new FrpClientDocument($"webServer={{ port=7400, addr='{addr}', user='u', password='p' }}\n[[proxies]]\nname='game'");
        var result = await new FrpConnectionProbe(doc).CheckAsync(doc.Mappings, default);
        Assert.Equal(new(FrpConnectionState.ApiUnavailable, Detail: "webServer.addr"), Assert.Single(result));
    }

    [Fact]
    public async Task TcpChecksDistinguishPublicPortsFromSharedControlPortAndUdp()
    {
        using var control = new TcpListener(IPAddress.Loopback, 0);
        using var reachable = new TcpListener(IPAddress.Loopback, 0);
        using var refused = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        control.Start();
        reachable.Start();
        refused.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        var config = new FrpClientDocument($"""
            serverPort={((IPEndPoint)control.LocalEndpoint).Port}
            [[proxies]]
            name='open'
            remotePort={((IPEndPoint)reachable.LocalEndpoint).Port}
            [[proxies]]
            name='refused'
            remotePort={((IPEndPoint)refused.LocalEndPoint!).Port}
            [[proxies]]
            name='dynamic'
            [[proxies]]
            name='datagrams'
            type='udp'
            remotePort={((IPEndPoint)refused.LocalEndPoint!).Port}
            """);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var result = await new FrpConnectionProbe(config).CheckAsync(config.Mappings, timeout.Token);
        Assert.Equal(FrpConnectionState.PublicReachable, result[0].State);
        AssertMeasurement(result[0], FrpLatencyTarget.PublicTcp, reachable.LocalEndpoint, reachable: true);
        Assert.Equal(FrpConnectionState.PublicUnreachable, result[1].State);
        AssertMeasurement(result[1], FrpLatencyTarget.PublicTcp, refused.LocalEndPoint!, reachable: false);
        Assert.Equal(FrpConnectionState.ServerReachable, result[2].State);
        AssertMeasurement(result[2], FrpLatencyTarget.ServerTcp, control.LocalEndpoint, reachable: true);
        Assert.Equal(result[2], result[3]);
        using var accepted = await control.AcceptTcpClientAsync(timeout.Token);
        Assert.False(control.Pending());

        var quic = new FrpClientDocument("transport.protocol='quic'\n" + config.Source);
        var udp = quic.Mappings[^1];
        var probe = new FrpConnectionProbe(quic);
        var quicReading = Assert.Single(await probe.CheckAsync([udp], timeout.Token));
        Assert.Equal(FrpConnectionState.Unknown, quicReading.State);
        Assert.Equal(FrpLatencyTarget.ServerIcmp, quicReading.Latency?.Target);
        Assert.Equal("127.0.0.1", quicReading.Latency?.Endpoint);
        Assert.False(control.Pending());
        timeout.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => probe.CheckAsync([udp], timeout.Token));
    }

    private static void AssertMeasurement(FrpConnectionReading reading, FrpLatencyTarget target, EndPoint endpoint, bool reachable)
    {
        var latency = Assert.IsType<FrpLatency>(reading.Latency);
        Assert.Equal(target, latency.Target);
        Assert.Equal(endpoint.ToString(), latency.Endpoint);
        if (reachable)
        {
            Assert.True(latency.Duration >= TimeSpan.Zero);
            Assert.Null(latency.Error);
        }
        else
        {
            Assert.Null(latency.Duration);
            Assert.False(string.IsNullOrEmpty(latency.Error));
        }
    }
}
