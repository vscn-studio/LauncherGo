using System.Net;
using System.Net.Sockets;
using System.Reflection;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using LauncherGo.Services.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LauncherGo.Tests;

public sealed class RemoteControlTests
{
    public class Profiles : ServerAdministrationTests.ScheduleProxy
    {
        protected override object? Invoke(MethodInfo? m, object?[]? args)
        {
            if (m!.Name == "GetInstalledVersions") return new[] { "1.22.7" };
            if (m.Name == "CreateProfileAsync")
            {
                var p = new InstanceProfile { Id = "created", Name = (string)args![0]!, Version = (string)args[1]! };
                Profiles = [.. Profiles, p]; return Task.FromResult(p);
            }
            return base.Invoke(m, args);
        }
    }

    [Fact]
    public async Task PairedAgentEnforcesIdentityAndAccessAndPersistsAcrossRestart()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-agent-");
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var ct = timeout.Token;
            using var port = new TcpListener(IPAddress.Loopback, 0);
            port.Start(); var number = ((IPEndPoint)port.LocalEndpoint).Port; port.Stop();
            var p = new InstanceProfile { Id = "a", Name = "Remote A", Version = "1.22.7", DirectoryPath = root.CreateSubdirectory("world").FullName };
            File.WriteAllText(Path.Combine(p.DirectoryPath, "serverconfig.json"), "{}");
            File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(p.DirectoryPath, "Mods/kit")).FullName, "modinfo.json"),
                """{"modid":"kit","name":"Server kit","version":"2.1"}""");
            File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(p.DirectoryPath, "Logs")).FullName, "server-main.log"),
                "6.12.2026 10:00:00 [Notification] Remote log entry\n");
            var profiles = DispatchProxy.Create<IInstanceProfileService, Profiles>();
            ((Profiles)profiles).Profiles = [p];
            var servers = DispatchProxy.Create<IServerProcessService, ServerAdministrationTests.ServerProxy>();
            var runtime = (ServerAdministrationTests.ServerProxy)servers;
            runtime.Statuses = [new() { ProfileId = p.Id, IsRunning = true, OnlinePlayers = 3 }];
            using var host = new ServiceCollection().AddLogging().AddLauncherGoServices().AddSingleton(profiles).AddSingleton(servers).BuildServiceProvider();
            using var clientServices = new ServiceCollection().AddLogging().AddLauncherGoServices().BuildServiceProvider();
            var agent = host.GetRequiredService<IRemoteControlService>();
            var client = clientServices.GetRequiredService<IRemoteControlService>();
            var workspace = root.FullName;
            var clients = root.CreateSubdirectory("client").FullName;
            var settings = new RemoteAgentSettings(true, "127.0.0.1", number, false);
            Assert.False(agent.Settings(workspace).Enabled);
            await agent.ConfigureAsync(workspace, settings, ct);
            var key = await agent.PairingKeyAsync(workspace, false, ct);
            var c = new RemoteConnection(Guid.NewGuid(), "Home", $"https://127.0.0.1:{number}", key);
            await client.SaveConnectionAsync(clients, c, ct);
            Assert.Equal(c, Assert.Single(client.Connections(clients)));
            Assert.Empty(agent.Connections(workspace));
            var overview = await client.InspectAsync(c, ct);
            Assert.False(overview.AllowManagement);
            Assert.Equal(3, Assert.Single(overview.Instances).Players);
            Assert.Equal("1.22.7", Assert.Single(overview.Versions));
            Assert.Contains("Remote log entry", string.Join('\n', await client.LogsAsync(c, "a", ct)));
            Assert.Equal("kit", Assert.Single(await client.ModsAsync(c, "a", ct)).ModId);
            Assert.Equal(HttpStatusCode.Forbidden, (await Assert.ThrowsAsync<HttpRequestException>(() => client.ExecuteAsync(c, "a", new("stop"), ct))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await Assert.ThrowsAsync<HttpRequestException>(() => client.LogsAsync(c, "unregistered", ct))).StatusCode);
            var pieces = key.Split('.');
            var wrongPin = c with { PairingKey = $"LG1.{new string('0',64)}.{pieces[2]}" };
            Assert.Null((await Assert.ThrowsAsync<HttpRequestException>(() => client.InspectAsync(wrongPin, ct))).StatusCode);
            await Assert.ThrowsAsync<ArgumentException>(() => client.InspectAsync(c with { Endpoint = $"http://127.0.0.1:{number}" }, ct));
            var next = await agent.PairingKeyAsync(workspace, true, ct);
            Assert.Equal(HttpStatusCode.Unauthorized, (await Assert.ThrowsAsync<HttpRequestException>(() => client.InspectAsync(c, ct))).StatusCode);
            c = c with { PairingKey = next };
            await client.SaveConnectionAsync(clients, c, ct);
            Assert.Equal(c, Assert.Single(client.Connections(clients)));
            await agent.StopAsync();
            await agent.ResumeAsync(workspace, ct);
            Assert.Equal("Remote A", Assert.Single((await client.InspectAsync(c, ct)).Instances).Name);
            await agent.ConfigureAsync(workspace, settings with { Enabled = false }, ct);
            await agent.ConfigureAsync(workspace, settings with { AllowManagement = true }, ct);
            await client.ExecuteAsync(c, "a", new("command","/list"), ct);
            await client.CreateAsync(c, new("New world","1.22.7"), ct);
            Assert.Equal(2, (await client.InspectAsync(c, ct)).Instances.Length);
            Assert.Equal(("a", "/list"), Assert.Single(runtime.Commands));
            Assert.Equal(HttpStatusCode.BadRequest, (await Assert.ThrowsAsync<HttpRequestException>(() =>
                client.ExecuteAsync(c,"a",new("command","/list\n/stop"),ct))).StatusCode);
            Assert.Single(runtime.Commands);
            await agent.ConfigureAsync(workspace, settings with { Enabled = false }, ct);
            await agent.ResumeAsync(workspace, ct);
            Assert.False(agent.IsRunning);
            await client.ForgetAsync(clients,c.Id,ct);
            Assert.Empty(client.Connections(clients));
        }
        finally { root.Delete(true); }
    }
}
