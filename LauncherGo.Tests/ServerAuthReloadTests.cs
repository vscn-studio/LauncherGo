using System.Reflection;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.ServerAuth.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ServerAuthReloadTests
{
    [Theory]
    [InlineData(true, 5, 10)]
    [InlineData(false, 5, 95)]
    [InlineData(false, 90, 10)]
    [InlineData(false, 600, 10)]
    public void OnlyNewlyStartedServersGetExtraTimeForWorldLoading(bool ready, int uptime, int seconds)
    {
        var now = DateTimeOffset.UtcNow;
        var status = new ServerRuntimeStatus { IsReady = ready, StartedAtUtc = now.AddSeconds(-uptime) };
        Assert.Equal(TimeSpan.FromSeconds(seconds), ServerAuthReload.ReceiptTimeout(status, now));
    }

    [Fact]
    public async Task StoppedServer_DoesNotSendReload()
    {
        var process = FakeProcess.Create();
        process.Status = new ServerRuntimeStatus();
        Assert.False(await ServerAuthReload.ReloadAsync(process.Service, "one"));
        Assert.Empty(process.Commands);
        Assert.Null(process.Output);
    }

    [Fact]
    public async Task UnavailableCommandChannel_IsReported()
    {
        var process = FakeProcess.Create();
        process.Status = new ServerRuntimeStatus { IsRunning = true };
        await Assert.ThrowsAsync<InvalidOperationException>(() => ServerAuthReload.ReloadAsync(process.Service, "one"));
        Assert.Empty(process.Commands);
    }

    [Fact]
    public async Task Reload_WaitsForMatchingProfileAndRequestAndUnsubscribes()
    {
        var process = FakeProcess.Create();
        var reload = ServerAuthReload.ReloadAsync(process.Service, "one");
        var command = Assert.Single(process.Commands);
        Assert.StartsWith("/serverauth reload ", command);
        process.Emit("other", command, "OK");
        process.Emit("one", "/serverauth reload unrelated", "OK");
        Assert.False(reload.IsCompleted);
        process.Emit("one", command, "OK");
        Assert.True(await reload);
        Assert.Null(process.Output);
    }

    [Fact]
    public async Task Reload_ReportsServerErrorAndUnsubscribes()
    {
        var process = FakeProcess.Create();
        var reload = ServerAuthReload.ReloadAsync(process.Service, "one");
        process.Emit("one", Assert.Single(process.Commands), "ERROR Invalid config");
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => reload);
        Assert.Equal("Invalid config", error.Message);
        Assert.Null(process.Output);
    }

    [Fact]
    public async Task HostedServer_ReceivesLogReplyBeforeSendReturns()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "[Notification] [SERVER-AUTH] reload previous ERROR Old message\n");
            var process = FakeProcess.Create();
            process.OnSend = command =>
            {
                var id = command.Split(' ')[2];
                File.AppendAllText(path, $"24.12.2026 02:29:24 [Notification] Handling Console Command {command}\r\n" +
                    $"24.12.2026 02:29:24 [Notification] [SERVER-AUTH] reload {id} OK\r\n");
            };
            Assert.True(await ServerAuthReload.ReloadAsync(process.Service, "one", mainLogPath: path));
            Assert.Single(process.Commands);
            Assert.Null(process.Output);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task LogReply_RequiresMatchingRequestAndCompleteLineAfterRotation()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, new string('x', 2048));
            var process = FakeProcess.Create();
            var reload = ServerAuthReload.ReloadAsync(process.Service, "one", mainLogPath: path);
            var id = Assert.Single(process.Commands).Split(' ')[2];
            File.WriteAllText(path, "[Notification] [SERVER-AUTH] reload unrelated OK\n" +
                $"[Error] [SERVER-AUTH] reload {id} ERROR 监听地址");
            await Task.Delay(350);
            Assert.False(reload.IsCompleted);
            File.AppendAllText(path, "已被占用\n");
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => reload);
            Assert.Equal("监听地址已被占用", error.Message);
            Assert.Null(process.Output);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task MissingLog_StillAcceptsConsoleAcknowledgement()
    {
        var process = FakeProcess.Create();
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var reload = ServerAuthReload.ReloadAsync(process.Service, "one", mainLogPath: path);
        process.Emit("one", Assert.Single(process.Commands), "OK");
        Assert.True(await reload);
        Assert.Null(process.Output);
    }

    [Fact]
    public async Task SendTimeout_IsNotReportedAsMissingAcknowledgement()
    {
        var process = FakeProcess.Create();
        process.OnSend = _ => throw new TimeoutException("Transport timeout");
        var error = await Assert.ThrowsAsync<TimeoutException>(() => ServerAuthReload.ReloadAsync(process.Service, "one"));
        Assert.Equal("Transport timeout", error.Message);
        Assert.Null(process.Output);
    }

    [Fact]
    public async Task MissingResponse_ReportsTimeoutAndUnsubscribes()
    {
        var process = FakeProcess.Create();
        var error = await Assert.ThrowsAsync<TimeoutException>(() =>
            ServerAuthReload.ReloadAsync(process.Service, "one", timeout: TimeSpan.FromMilliseconds(20)));
        Assert.Contains("1.1.2", error.Message);
        Assert.Contains(Assert.Single(process.Commands).Split(' ')[2], error.Message);
        Assert.Null(process.Output);
    }

    [Fact]
    public async Task Cancellation_Unsubscribes()
    {
        var process = FakeProcess.Create();
        using var cancellation = new CancellationTokenSource();
        var reload = ServerAuthReload.ReloadAsync(process.Service, "one", cancellation.Token);
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => reload);
        Assert.Null(process.Output);
    }

    public class FakeProcess : DispatchProxy
    {
        public IServerProcessService Service { get; private set; } = null!;
        public ServerRuntimeStatus Status { get; set; } = new() { IsRunning = true, CanSendCommands = true };
        public List<string> Commands { get; } = [];
        public Action<string>? OnSend { get; set; }
        public EventHandler<ServerOutputLine>? Output { get; private set; }

        public static FakeProcess Create()
        {
            var service = DispatchProxy.Create<IServerProcessService, FakeProcess>();
            var fake = (FakeProcess)service;
            fake.Service = service;
            return fake;
        }

        public void Emit(string profileId, string command, string result)
        {
            var requestId = command.Split(' ')[2];
            Output?.Invoke(this, new ServerOutputLine
            {
                ProfileId = profileId,
                Line = "[Notification] [SERVER-AUTH] reload " + requestId + " " + result
            });
        }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method!.Name)
            {
                case "GetCurrentStatus": return Status;
                case "SendCommandAsync":
                    var command = (string)args![1]!;
                    Commands.Add(command);
                    OnSend?.Invoke(command);
                    return Task.CompletedTask;
                case "add_ProfileOutputReceived": Output += (EventHandler<ServerOutputLine>)args![0]!; return null;
                case "remove_ProfileOutputReceived": Output -= (EventHandler<ServerOutputLine>)args![0]!; return null;
                default: throw new NotSupportedException(method.Name);
            }
        }
    }
}
