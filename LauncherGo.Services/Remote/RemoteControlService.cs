using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;

namespace LauncherGo.Services;

internal sealed partial class RemoteControlService(IServiceProvider services, ILogger<RemoteControlService> logger) : IRemoteControlService, IDisposable
{
    private sealed record Store(RemoteAgentSettings Agent, RemoteConnection[] Connections, string Secret, string HostingSecret = "",
        bool? BasicManagement = null)
    {
        internal static Store Empty => new(new(), [], "");
    }

    private readonly SemaphoreSlim _lifecycle = new(1, 1);
    private WebApplication? _app;
    private X509Certificate2? _certificate;
    private FileStream? _owner;
    private string? _activeWorkspace;
    public bool IsRunning => Volatile.Read(ref _app) != null;
    private static string DirectoryFor(string workspace) => Path.Combine(Path.GetFullPath(workspace), ".launchergo", "remote-control");
    private static string StorePath(string workspace) => Path.Combine(DirectoryFor(workspace), "settings.json");
    private static Store Read(string workspace)
    {
        var path = StorePath(workspace);
        if (!File.Exists(path)) return Store.Empty;
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        return JsonSerializer.Deserialize<Store>(file) ?? throw new InvalidDataException("Invalid remote control settings.");
    }

    public RemoteAgentSettings Settings(string workspace) => Read(workspace).Agent;
    public IReadOnlyList<RemoteConnection> Connections(string workspace) => Read(workspace).Connections;

    // Both the GUI and the CLI may use this workspace. Publish complete, owner-only files with an atomic rename.
    private static void WritePrivate(string path, byte[] bytes)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            FileStream stream;
            if (OperatingSystem.IsWindows())
            {
                using var identity = WindowsIdentity.GetCurrent();
                var acl = new FileSecurity();
                acl.SetAccessRuleProtection(true, false);
                acl.AddAccessRule(new FileSystemAccessRule(identity.User!, FileSystemRights.FullControl, AccessControlType.Allow));
                stream = new FileInfo(temp).Create(FileMode.CreateNew, FileSystemRights.FullControl, FileShare.None, 4096, FileOptions.None, acl);
            }
            else stream = new FileStream(temp, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write,
                Share = FileShare.None, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite });
            using (stream) { stream.Write(bytes); stream.Flush(true); }
            File.Move(temp, path, true);
        }
        finally { File.Delete(temp); }
    }

    private static async Task UpdateAsync(string workspace, Func<Store, Store> update, CancellationToken token)
    {
        using var guard = await BackgroundHostFiles.AcquireControlAsync(DirectoryFor(workspace), token).ConfigureAwait(false);
        var before = Read(workspace);
        var after = update(before);
        if (after != before) WritePrivate(StorePath(workspace), JsonSerializer.SerializeToUtf8Bytes(after));
    }

    private static X509Certificate2 LoadCertificate(string workspace)
    {
        var path = Path.Combine(DirectoryFor(workspace), "agent.pfx");
        if (!File.Exists(path))
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var request = new CertificateRequest("CN=LauncherGo Agent", key, HashAlgorithmName.SHA256);
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
            using var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddYears(10));
            WritePrivate(path, cert.Export(X509ContentType.Pfx));
        }
        // Windows Schannel requires an accessible key container for an inbound TLS credential.
        return X509CertificateLoader.LoadPkcs12FromFile(path, null,
            OperatingSystem.IsWindows() ? X509KeyStorageFlags.UserKeySet : X509KeyStorageFlags.EphemeralKeySet);
    }

    public async Task<string> PairingKeyAsync(string workspace, bool rotate, CancellationToken token)
    {
        using var guard = await BackgroundHostFiles.AcquireControlAsync(DirectoryFor(workspace), token).ConfigureAwait(false);
        using var cert = LoadCertificate(workspace);
        var store = Read(workspace);
        bool hosting = store.Agent.AllowManagement && store.Agent.AllowHosting;
        if (rotate || store.Secret.Length == 0 || hosting && string.IsNullOrEmpty(store.HostingSecret))
        {
            store = store with { Secret = rotate || store.Secret.Length == 0 ? NewSecret() : store.Secret,
                HostingSecret = rotate || string.IsNullOrEmpty(store.HostingSecret) ? NewSecret() : store.HostingSecret };
            WritePrivate(StorePath(workspace), JsonSerializer.SerializeToUtf8Bytes(store));
        }
        return $"LG1.{cert.GetCertHashString(HashAlgorithmName.SHA256)}.{(hosting ? store.HostingSecret : store.Secret)}";
    }

    private static string NewSecret() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public Task SaveConnectionAsync(string workspace, RemoteConnection connection, CancellationToken token)
    {
        var endpoint = Endpoint(connection.Endpoint);
        ParseKey(connection.PairingKey);
        if (connection.Id == Guid.Empty || string.IsNullOrWhiteSpace(connection.Name)) throw new ArgumentException("Enter a connection name.");
        var item = connection with { Name = connection.Name.Trim(), Endpoint = endpoint.GetLeftPart(UriPartial.Authority), PairingKey = connection.PairingKey.Trim() };
        return UpdateAsync(workspace, s => s with { Connections = s.Connections.Where(c => c.Id != item.Id).Append(item).ToArray() }, token);
    }

    public Task ForgetAsync(string workspace, Guid id, CancellationToken token) =>
        UpdateAsync(workspace, s => s with { Connections = s.Connections.Where(c => c.Id != id).ToArray() }, token);

    public async Task ResumeAsync(string workspace, CancellationToken token)
    {
        var settings = Settings(workspace);
        if (settings.Enabled) await ConfigureAsync(workspace, settings, token).ConfigureAwait(false);
    }

    public async Task ConfigureAsync(string workspace, RemoteAgentSettings settings, CancellationToken token)
    {
        if (!System.Net.IPAddress.TryParse(settings.ListenAddress, out var address) || settings.Port is < 1 or > 65535)
            throw new ArgumentException("Enter a valid listening IP address and port (1–65535).");
        if (settings.AllowHosting && !settings.AllowManagement)
            throw new ArgumentException("Full hosting requires management access.");
        await _lifecycle.WaitAsync(token).ConfigureAwait(false);
        FileStream? lease = null;
        try
        {
            if (_app != null && _activeWorkspace != workspace) throw new InvalidOperationException("The agent is serving another workspace.");
            if (_app != null && settings.Enabled)
            {
                if (Settings(workspace) != settings) throw new InvalidOperationException("Stop the agent before changing its settings.");
                return;
            }
            if (_app == null) lease = BackgroundHostFiles.AcquireHost(DirectoryFor(workspace));
            if (settings.Enabled)
            {
                await PairingKeyAsync(workspace, false, token).ConfigureAwait(false);
                using var guard = await BackgroundHostFiles.AcquireControlAsync(DirectoryFor(workspace), token).ConfigureAwait(false);
                var cert = LoadCertificate(workspace);
                WebApplication? app = null;
                try
                {
                    app = BuildAgent(workspace, address, settings, cert);
                    await app.StartAsync(token).ConfigureAwait(false);
                    var store = Read(workspace);
                    var next = store with { Agent = settings, BasicManagement = settings.AllowHosting
                        ? store.BasicManagement ?? store.Agent.AllowManagement : settings.AllowManagement };
                    if (settings.AllowHosting && string.IsNullOrEmpty(next.HostingSecret)) next = next with { HostingSecret = NewSecret() };
                    if (next != store) WritePrivate(StorePath(workspace), JsonSerializer.SerializeToUtf8Bytes(next));
                    _certificate = cert;
                    _owner = lease;
                    lease = null;
                    _activeWorkspace = workspace;
                    Volatile.Write(ref _app, app);
                }
                catch { try { if (app != null) await app.DisposeAsync(); } finally { cert.Dispose(); } throw; }
            }
            else
            {
                await UpdateAsync(workspace, s => s with { Agent = settings }, token).ConfigureAwait(false);
                await StopCoreAsync().ConfigureAwait(false);
            }
        }
        finally { lease?.Dispose(); _lifecycle.Release(); }
    }

    private async Task StopCoreAsync()
    {
        if (_app is not { } app) return;
        try { await app.StopAsync().ConfigureAwait(false); }
        finally
        {
            Volatile.Write(ref _app, null);
            _activeWorkspace = null;
            try { await app.DisposeAsync().ConfigureAwait(false); }
            finally { _certificate?.Dispose(); _certificate = null; _owner?.Dispose(); _owner = null; }
        }
    }

    public async Task StopAsync()
    {
        await _lifecycle.WaitAsync().ConfigureAwait(false);
        try { await StopCoreAsync().ConfigureAwait(false); }
        finally { _lifecycle.Release(); }
    }

    public void Dispose() => StopAsync().GetAwaiter().GetResult();
}
