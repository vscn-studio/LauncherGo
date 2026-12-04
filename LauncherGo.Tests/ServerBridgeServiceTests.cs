using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ServerBridgeServiceTests
{
    [Theory]
    [InlineData("launchergoserverbridge")]
    [InlineData("launchergocommandbridge")]
    public async Task RequiredBridgeReplacesDamagedFilesAndMigratesLegacyInstall(string legacyId)
    {
        var root = Directory.CreateTempSubdirectory("launchergo-required-bridge-");
        var profile = new InstanceProfile { Id = "bridge-migration", DirectoryPath = root.FullName };
        var archive = Path.Combine(root.FullName, "Mods", "Server Bridge-3.0.0.zip");
        var config = Path.Combine(root.FullName, "serverconfig.json");
        var legacy = root.CreateSubdirectory(Path.Combine("Mods", "Old Bridge")).FullName;
        var legacyConfig = Path.Combine(root.CreateSubdirectory("ModConfig").FullName, legacyId + ".json");
        try
        {
            var service = new ServerBridgeService(new InstanceServerConfigService());
            Assert.Equal(ServerBridgeDeployment.Install, await service.InspectDeploymentAsync(profile));
            File.WriteAllText(config, JsonSerializer.Serialize(new { WorldConfig = new { DisabledMods = new[] { "other@1.0.0", legacyId + "@1.0.0", "serverbridge" } } }));
            await File.WriteAllTextAsync(Path.Combine(legacy, "modinfo.json"), JsonSerializer.Serialize(new { modid = legacyId }));
            await File.WriteAllTextAsync(legacyConfig, """{"enabled":false,"port":28701,"commandTimeoutMilliseconds":2456,"includePerformanceInfo":false}""");
            Assert.Equal(ServerBridgeDeployment.Repair, await service.InspectDeploymentAsync(profile));
            await service.EnsureServerBridgeModDeployedAsync(profile);
            Assert.Equal(ServerBridgeDeployment.Ready, await service.InspectDeploymentAsync(profile));
            Assert.False(Directory.Exists(legacy));
            Assert.Single(Directory.EnumerateFiles(Path.Combine(root.FullName, "Backups"), "modinfo.json", SearchOption.AllDirectories));
            var settings = await service.LoadSettingsAsync(profile);
            Assert.True(settings.Enabled);
            Assert.Equal(28701, settings.Port);
            Assert.Equal(legacyId == "launchergocommandbridge" ? 2456 : 5000, settings.QueryTimeoutMilliseconds);
            Assert.False(settings.IncludePerformanceInfo);
            Assert.Equal("other@1.0.0", JsonDocument.Parse(File.ReadAllText(config)).RootElement
                .GetProperty("WorldConfig").GetProperty("DisabledMods").EnumerateArray().Single().GetString());

            var original = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "EmbeddedMods", "serverbridge", "serverbridge.dll"));
            var lastWrite = File.GetLastWriteTimeUtc(archive);
            var settingsPath = Path.Combine(root.FullName, "ModConfig", "serverbridge.json");
            var settingsWrite = File.GetLastWriteTimeUtc(settingsPath);
            await service.EnsureServerBridgeModDeployedAsync(profile);
            Assert.Equal(lastWrite, File.GetLastWriteTimeUtc(archive));
            Assert.Equal(settingsWrite, File.GetLastWriteTimeUtc(settingsPath));
            await service.SetServerBridgeModEnabledAsync(profile, false);
            Assert.Equal(ServerBridgeDeployment.Enable, await service.InspectDeploymentAsync(profile));
            using (var zip = ZipFile.Open(archive, ZipArchiveMode.Update))
            {
                using var dll = zip.GetEntry("serverbridge.dll")!.Open();
                dll.WriteByte((byte)(original[0] ^ 0xff));
            }
            Assert.Equal(ServerBridgeDeployment.Repair, await service.InspectDeploymentAsync(profile));
            await Task.WhenAll(service.EnsureServerBridgeModDeployedAsync(profile), service.EnsureServerBridgeModDeployedAsync(profile));
            using var repaired = ZipFile.OpenRead(archive);
            using var content = new MemoryStream();
            using (var dll = repaired.GetEntry("serverbridge.dll")!.Open()) await dll.CopyToAsync(content);
            Assert.Equal(original, content.ToArray());
            Assert.Single(Directory.EnumerateFiles(Path.Combine(root.FullName, "Backups"), "*.zip", SearchOption.AllDirectories));
            Assert.Equal(ServerBridgeDeployment.Ready, await service.InspectDeploymentAsync(profile));
            Assert.Single(Directory.EnumerateFileSystemEntries(Path.Combine(root.FullName, "Mods")));
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public async Task HealthyDirectoryIsReusedAndDamagedDirectoryIsBackedUpOnMigration()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-existing-bridge-");
        try
        {
            var service = new ServerBridgeService(new InstanceServerConfigService());
            var profile = new InstanceProfile { Id = "existing", DirectoryPath = root.FullName };
            var folder = root.CreateSubdirectory(Path.Combine("Mods", "Server Bridge-3.0.0")).FullName;
            foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "EmbeddedMods", "serverbridge")))
                File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
            File.WriteAllText(Path.Combine(root.FullName, "serverconfig.json"), "{}");
            await service.EnsureServerBridgeModDeployedAsync(profile);
            Assert.Equal(ServerBridgeDeployment.Ready, await service.InspectDeploymentAsync(profile));
            Assert.False(File.Exists(folder + ".zip"));

            File.Delete(Path.Combine(folder, "modinfo.json"));
            Assert.Equal(ServerBridgeDeployment.Repair, await service.InspectDeploymentAsync(profile));
            await service.EnsureServerBridgeModDeployedAsync(profile);
            Assert.False(Directory.Exists(folder));
            Assert.True(File.Exists(folder + ".zip"));
            Assert.Single(Directory.EnumerateFiles(Path.Combine(root.FullName, "Backups"), "serverbridge.dll", SearchOption.AllDirectories));
            Assert.Equal(ServerBridgeDeployment.Ready, await service.InspectDeploymentAsync(profile));
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public async Task RepairPreservesForeignArchiveAtDeploymentPath()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-bridge-collision-");
        try
        {
            var service = new ServerBridgeService(new InstanceServerConfigService());
            var profile = new InstanceProfile { Id = "collision", DirectoryPath = root.FullName };
            var path = Path.Combine(root.CreateSubdirectory("Mods").FullName, "Server Bridge-3.0.0.zip");
            using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
            using (var writer = new StreamWriter(zip.CreateEntry("modinfo.json").Open()))
                writer.Write("""{"modid":"othermod"}""");
            var original = File.ReadAllBytes(path);
            await Assert.ThrowsAsync<IOException>(() => service.EnsureServerBridgeModDeployedAsync(profile));
            Assert.Equal(original, File.ReadAllBytes(path));
            Assert.Single(Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(path)!));
        }
        finally { root.Delete(true); }
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task SubscribeAsync_LatestSkipsHistoryOnReloadAndResumesOnReconnect(bool reload, bool serverRestart)
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-bridge-relay-");
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var firstReceived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondReceived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var received = new List<long>();
        var secondSequence = serverRestart ? 4L : 42L;
        try
        {
            var server = Task.Run(async () =>
            {
                for (var connection = 0; connection < 2; connection++)
                {
                    using var client = await listener.AcceptTcpClientAsync(cts.Token);
                    await using var stream = client.GetStream();
                    using var reader = new StreamReader(stream, Encoding.UTF8, false, leaveOpen: true);
                    using var request = JsonDocument.Parse((await reader.ReadLineAsync(cts.Token))!);
                    Assert.Equal(connection == 0 || reload ? long.MaxValue : 41L, request.RootElement.GetProperty("since").GetInt64());
                    var cursor = connection == 1 && serverRestart ? 3 : 40 + connection;
                    await stream.WriteAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
                    {
                        version = 2, success = true, data = new { currentSequence = cursor, oldestSequence = 1 }
                    }) + "\n"), cts.Token);
                    // Even if a bridge sends replay/duplicates, only the next live event is relayed.
                    foreach (var sequence in new long[] { 1, cursor, cursor + 1 })
                        await stream.WriteAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
                        {
                            version = 2, type = "event", sequence, @event = "chat",
                            timestampUtc = DateTimeOffset.UtcNow, data = new { name = "Ada", message = "hello" }
                        }) + "\n"), cts.Token);
                    if (connection == 1 && serverRestart)
                    {
                        // Sequence reset triggers the existing status/player snapshot refresh.
                        foreach (var method in new[] { "server.status", "players.list" })
                        {
                            using var queryClient = await listener.AcceptTcpClientAsync(cts.Token);
                            await using var queryStream = queryClient.GetStream();
                            using var queryReader = new StreamReader(queryStream, Encoding.UTF8, false, leaveOpen: true);
                            using var query = JsonDocument.Parse((await queryReader.ReadLineAsync(cts.Token))!);
                            Assert.Equal(method, query.RootElement.GetProperty("method").GetString());
                            await queryStream.WriteAsync(Encoding.UTF8.GetBytes("{\"version\":2,\"success\":true,\"data\":{}}\n"), cts.Token);
                        }
                    }
                    await (connection == 0 ? releaseFirst.Task : secondReceived.Task).WaitAsync(cts.Token);
                }
            }, cts.Token);
            var profile = new InstanceProfile { Id = "relay-test", DirectoryPath = directory.FullName };
            var service = new ServerBridgeService(new UnusedServerConfigService());
            await service.SaveSettingsAsync(profile, new ServerBridgeSettings
            {
                Enabled = true, Port = ((IPEndPoint)listener.LocalEndpoint).Port, AccessToken = new string('c', 64)
            }, cts.Token);
            Task Handle(ServerBridgeEvent value)
            {
                lock (received) received.Add(value.Sequence);
                if (value.Sequence == 41) firstReceived.TrySetResult();
                if (value.Sequence == secondSequence) secondReceived.TrySetResult();
                return Task.CompletedTask;
            }
            var options = new ServerBridgeSubscriptionOptions { Events = ["chat"], StartFromLatest = true };
            await using var subscription = await service.SubscribeAsync(profile, options, Handle, cts.Token);
            await firstReceived.Task.WaitAsync(cts.Token);
            if (reload) await subscription.DisposeAsync();
            releaseFirst.TrySetResult();
            await using var restarted = reload ? await service.SubscribeAsync(profile, options, Handle, cts.Token) : null;
            await secondReceived.Task.WaitAsync(cts.Token);
            await server;
            lock (received) Assert.Equal(new long[] { 41, secondSequence }, received);
        }
        finally { directory.Delete(true); }
    }

    [Fact]
    public async Task SubscribeAsync_LatestWithoutCursorRejectsSubscriptionInsteadOfRelayingHistory()
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-bridge-no-cursor-");
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            var server = Task.Run(async () =>
            {
                using var client = await listener.AcceptTcpClientAsync(cts.Token);
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8, false, leaveOpen: true);
                await reader.ReadLineAsync(cts.Token);
                await stream.WriteAsync(Encoding.UTF8.GetBytes("{\"version\":2,\"success\":true}\n"), cts.Token);
            }, cts.Token);
            var profile = new InstanceProfile { Id = "no-cursor", DirectoryPath = directory.FullName };
            var service = new ServerBridgeService(new UnusedServerConfigService());
            await service.SaveSettingsAsync(profile, new ServerBridgeSettings
            {
                Enabled = true, Port = ((IPEndPoint)listener.LocalEndpoint).Port, AccessToken = new string('c', 64)
            }, cts.Token);
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.SubscribeAsync(profile,
                new ServerBridgeSubscriptionOptions { StartFromLatest = true }, _ => throw new Exception("History must not be relayed"), cts.Token));
            Assert.Equal(ServiceMessages.Get("ServerBridgeServerBridgeDidNotReturnAValid"), error.Message);
            await server;
        }
        finally { directory.Delete(true); }
    }

    [Fact]
    public async Task QueryAsync_WhenDisabled_ReturnsStructuredBridgeDisabledError()
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-server-bridge-disabled-");
        try
        {
            var profile = new InstanceProfile { Id = "disabled-test", DirectoryPath = directory.FullName };
            var service = new ServerBridgeService(new UnusedServerConfigService());
            await service.SaveSettingsAsync(profile, new ServerBridgeSettings { Enabled = false }, CancellationToken.None);
            var result = await service.QueryAsync(profile, "server.status");
            Assert.False(result.Success);
            Assert.Equal("bridge-disabled", result.ErrorCode);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public async Task SubscribeAsync_SendsSinceAndDispatchesEvents()
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-server-bridge-subscribe-");
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var received = new TaskCompletionSource<ServerBridgeEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            var server = Task.Run(async () =>
            {
                using var client = await listener.AcceptTcpClientAsync(cts.Token);
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8, false, leaveOpen: true);
                var line = await reader.ReadLineAsync(cts.Token);
                using var request = JsonDocument.Parse(line!);
                Assert.Equal("subscribe", request.RootElement.GetProperty("type").GetString());
                Assert.Equal(40, request.RootElement.GetProperty("since").GetInt64());
                await stream.WriteAsync(Encoding.UTF8.GetBytes("{\"version\":2,\"success\":true}\n"), cts.Token);
                await stream.WriteAsync(Encoding.UTF8.GetBytes("{\"version\":2,\"type\":\"event\",\"sequence\":41,\"event\":\"player.joined\",\"timestampUtc\":\"2026-01-01T00:00:00Z\",\"data\":{\"name\":\"Ada\"}}\n"), cts.Token);
                await received.Task.WaitAsync(cts.Token);
            }, cts.Token);
            var profile = new InstanceProfile { Id = "subscribe-test", DirectoryPath = directory.FullName };
            var service = new ServerBridgeService(new UnusedServerConfigService());
            await service.SaveSettingsAsync(profile, new ServerBridgeSettings { Enabled = true, Port = port, AccessToken = new string('c', 64) }, cts.Token);
            await using var subscription = await service.SubscribeAsync(profile,
                new ServerBridgeSubscriptionOptions { Events = ["player.joined"], Since = 40 },
                value => { received.TrySetResult(value); return Task.CompletedTask; }, cts.Token);
            var evt = await received.Task.WaitAsync(cts.Token);
            Assert.Equal(41, evt.Sequence);
            Assert.Equal("Ada", evt.Data["name"]?.GetValue<string>());
            await server;
        }
        finally
        {
            listener.Stop();
            directory.Delete(true);
        }
    }

    [Fact]
    public async Task QueryAsync_SendsProtocolV2AndReturnsStructuredData()
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-server-bridge-query-");
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            var server = Task.Run(async () =>
            {
                using var client = await listener.AcceptTcpClientAsync(cts.Token);
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8, false, leaveOpen: true);
                var line = await reader.ReadLineAsync(cts.Token);
                using var request = JsonDocument.Parse(line!);
                Assert.Equal(2, request.RootElement.GetProperty("version").GetInt32());
                Assert.Equal("query", request.RootElement.GetProperty("type").GetString());
                Assert.Equal("server.status", request.RootElement.GetProperty("method").GetString());
                var response = Encoding.UTF8.GetBytes("{\"version\":2,\"id\":\"reply\",\"success\":true,\"data\":{\"status\":\"online\"}}\n");
                await stream.WriteAsync(response, cts.Token);
            }, cts.Token);
            var profile = new InstanceProfile { Id = "query-test", DirectoryPath = directory.FullName };
            var service = new ServerBridgeService(new UnusedServerConfigService());
            await service.SaveSettingsAsync(profile, new ServerBridgeSettings { Enabled = true, Port = port, AccessToken = new string('b', 64) }, cts.Token);
            var result = await service.QueryAsync(profile, "server.status", cancellationToken: cts.Token);
            Assert.True(result.Success);
            Assert.Equal("online", result.Data?["status"]?.GetValue<string>());
            await server;
        }
        finally
        {
            listener.Stop();
            directory.Delete(true);
        }
    }

    [Fact]
    public async Task RotateAccessTokenAsync_UpdatesTheRunningBridgeAndPersistsItsReplacement()
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-server-bridge-rotate-");
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var originalToken = new string('a', 64);
        using var testCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var releaseBridgeConnection = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            var receivedRequest = new TaskCompletionSource<JsonDocument>(TaskCreationOptions.RunContinuationsAsynchronously);
            var bridgeTask = RespondToRotationAsync(listener, receivedRequest, releaseBridgeConnection.Task, testCts.Token);
            var profile = new InstanceProfile { Id = "bridge-test", DirectoryPath = directory.FullName };
            var service = new ServerBridgeService(new UnusedServerConfigService());
            await service.SaveSettingsAsync(profile, new ServerBridgeSettings
            {
                Enabled = true,
                Port = port,
                AccessToken = originalToken,
                QueryTimeoutMilliseconds = 5000,
                MaxCommandLength = 4096,
                AllowRelayFallback = true
            }, testCts.Token);

            try
            {
                await service.RotateAccessTokenAsync(profile, testCts.Token);
            }
            catch
            {
                releaseBridgeConnection.TrySetResult();
                await bridgeTask;
                throw;
            }

            releaseBridgeConnection.SetResult();
            await bridgeTask;

            using var request = await receivedRequest.Task.WaitAsync(testCts.Token);
            Assert.Equal("rotate-token", request.RootElement.GetProperty("type").GetString());
            Assert.Equal(originalToken, request.RootElement.GetProperty("token").GetString());
            var replacementToken = request.RootElement.GetProperty("newToken").GetString();
            Assert.NotNull(replacementToken);
            Assert.NotEqual(originalToken, replacementToken);
            Assert.Matches("^[0-9a-f]{64}$", replacementToken);

            var persisted = await service.LoadSettingsAsync(profile, testCts.Token);
            Assert.Equal(replacementToken, persisted.AccessToken);
        }
        finally
        {
            // A failed client read must not leave the fake bridge waiting for the test timeout.
            releaseBridgeConnection.TrySetResult();
            listener.Stop();
            directory.Delete(recursive: true);
        }
    }

    private static async Task RespondToRotationAsync(
        TcpListener listener,
        TaskCompletionSource<JsonDocument> receivedRequest,
        Task releaseConnection,
        CancellationToken cancellationToken)
    {
        using var client = await listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);

        var requestJson = await reader.ReadLineAsync(cancellationToken);
        Assert.False(string.IsNullOrWhiteSpace(requestJson));
        receivedRequest.TrySetResult(JsonDocument.Parse(requestJson));
        var response = Encoding.UTF8.GetBytes("{\"success\":true,\"bridgeVersion\":\"1.0.1\"}\n");
        await stream.WriteAsync(response, cancellationToken);
        await stream.FlushAsync(cancellationToken);
        await releaseConnection.WaitAsync(cancellationToken);
    }

    private sealed class UnusedServerConfigService : IInstanceServerConfigService
    {
        public Task<ServerCommonSettings> LoadServerSettingsAsync(InstanceProfile profile, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<WorldSettings> LoadWorldSettingsAsync(InstanceProfile profile, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<WorldRuleValue>> LoadWorldRulesAsync(InstanceProfile profile, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task SaveSettingsAsync(
            InstanceProfile profile,
            ServerCommonSettings serverSettings,
            WorldSettings worldSettings,
            IReadOnlyList<WorldRuleValue> rules,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<string> LoadRawJsonAsync(InstanceProfile profile, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task SaveRawJsonAsync(InstanceProfile profile, string json, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task ImportRawJsonAsync(InstanceProfile profile, string jsonFilePath, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
