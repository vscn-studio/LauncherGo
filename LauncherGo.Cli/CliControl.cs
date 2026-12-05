using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using LauncherGo.PluginSdk.Hosting;

namespace LauncherGo.Cli;

internal sealed record CliRequest(string[] Args, string Directory, string? Runtime, bool Interactive);
internal sealed record CliReply(int Code, string Text, string[]? Versions = null);

// The workspace lock elects a single writer, including during startup and shutdown.
// The endpoint changes on each service start. The OS authenticates both ends of the pipe.
internal sealed class CliControl(string workspace)
{
    private const PipeOptions Options = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;
    private readonly string _directory = Path.Combine(workspace, ".runtime", "cli");
    private string EndpointFile => Path.Combine(_directory, "endpoint.json");
    private NamedPipeClientStream? _client;

    public async Task<FileStream?> AcquireOrConnectAsync(bool serving, CancellationToken token)
    {
        Directory.CreateDirectory(_directory);
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try { return BackgroundHostFiles.AcquireHost(_directory); }
            catch (IOException) when (DateTime.UtcNow < deadline) { }
            if (BackgroundHostFiles.Read<string>(EndpointFile) is { } name && Guid.TryParseExact(name, "N", out _))
            {
                var client = new NamedPipeClientStream(".", "launchergo-cli-" + name, PipeDirection.InOut, Options);
                try
                {
                    await client.ConnectAsync(150, token);
                    if (serving) throw new InvalidOperationException("A LauncherGo service already manages this workspace.");
                    _client = client;
                    return null;
                }
                catch (Exception ex) when (ex is TimeoutException or IOException) { }
                finally { if (_client != client) client.Dispose(); }
            }
            await Task.Delay(100, token);
        }
    }

    private static StreamWriter Writer(Stream stream) => new(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };

    public async Task<CliReply> SendAsync(CliRequest request, CancellationToken token)
    {
        using var pipe = _client ?? throw new InvalidOperationException("Missing service connection.");
        using var input = new StreamReader(pipe, leaveOpen: true);
        using var output = Writer(pipe);
        await output.WriteLineAsync(JsonSerializer.Serialize(request).AsMemory(), token);
        while (true)
        {
            string line = await input.ReadLineAsync(token) ?? throw new IOException("The manager disconnected. Check the command's result before retrying.");
            var reply = JsonSerializer.Deserialize<CliReply>(line) ?? throw new InvalidDataException("Invalid service reply.");
            if (reply.Versions == null) return reply;
            var version = await CliRuntimePicker.PromptAsync(reply.Text, reply.Versions, token);
            await output.WriteLineAsync(JsonSerializer.Serialize(version).AsMemory(), token);
        }
    }

    public async Task ListenAsync(CliCommands commands, CliRuntimePicker picker, CancellationToken token)
    {
        var name = Guid.NewGuid().ToString("N");
        using var pipe = new NamedPipeServerStream("launchergo-cli-" + name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, Options);
        try
        {
            await BackgroundHostFiles.WriteAsync(EndpointFile, name);
            while (!token.IsCancellationRequested)
            {
                await pipe.WaitForConnectionAsync(token);
                try
                {
                    using var input = new StreamReader(pipe, leaveOpen: true);
                    using var output = Writer(pipe);
                    var line = await input.ReadLineAsync(token);
                    if (line == null) continue;
                    var request = JsonSerializer.Deserialize<CliRequest>(line);
                    if (request?.Args is not { Length: > 0 } || !Path.IsPathFullyQualified(request.Directory))
                        throw new InvalidDataException("Invalid CLI command.");
                    async Task<string?> Ask(string executable, IReadOnlyList<string> versions, CancellationToken ct)
                    {
                        await output.WriteLineAsync(JsonSerializer.Serialize(new CliReply(0, executable, versions.ToArray())).AsMemory(), ct);
                        return JsonSerializer.Deserialize<string>(await input.ReadLineAsync(ct) ?? throw new EndOfStreamException());
                    }
                    picker.SetRequest(request.Runtime, request.Interactive ? Ask : null);
                    var reply = await commands.ExecuteAsync(request, token);
                    await output.WriteLineAsync(JsonSerializer.Serialize(reply).AsMemory(), token);
                }
                catch (Exception ex) when (ex is IOException or JsonException or InvalidDataException)
                {
                    Console.Error.WriteLine("CLI connection: " + ex.Message);
                }
                finally { picker.SetRequest(null, null); pipe.Disconnect(); }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally { File.Delete(EndpointFile); }
    }
}
