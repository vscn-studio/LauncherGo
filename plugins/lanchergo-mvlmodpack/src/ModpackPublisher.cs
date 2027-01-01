using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using LauncherGo.PluginSdk;
using Microsoft.AspNetCore.Builder;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.MvlModpack;

internal sealed record ModpackSettings(bool Enabled = false, int Port = 42422, string Host = "127.0.0.1")
{
    [JsonIgnore] public string ManifestUrl => new UriBuilder(Uri.UriSchemeHttp, Host, Port, ModpackEndpoint.Path).Uri.AbsoluteUri;
    [JsonIgnore] public string ImportUrl => "mvl://modpack/v1/import?url=" + Uri.EscapeDataString(ManifestUrl);

    public void Validate()
    {
        if (Port is < 1 or > 65535)
            throw new InvalidDataException(L("端口范围为 1 到 65535。", "Enter a port between 1 and 65535."));
        if (Uri.CheckHostName(Host) == UriHostNameType.Unknown)
            throw new InvalidDataException(L("请填写域名或 IP 地址。", "Enter a domain name or IP address."));
    }
}

internal sealed class ModpackPublisher
{
    private sealed record State(ModpackSettings Settings, string? Fingerprint = null, string? Version = null);
    private readonly ILauncherGoExtensionApi _api;
    private readonly string _profileId;
    private readonly string _modpackId;
    private readonly ExtensionSettingsFile<State> _file;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private State _state = new(new());
    private WebApplication? _server;
    private bool _stopped;
    private byte[]? _json;
    private long _nextScan;

    public ModpackPublisher(ILauncherGoExtensionApi api, string profileId)
    {
        _api = api;
        _profileId = profileId;
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(profileId));
        _modpackId = "mvl" + Convert.ToHexStringLower(digest.AsSpan(0, 16));
        _file = new(Path.Combine(api.DataDirectory, _modpackId), () => new(new()));
    }

    public ModpackSettings Settings => _state.Settings;
    public bool IsRunning => _server != null;
    public string? Version => _state.Version;
    public int ModCount { get; private set; }
    public string? Error { get; private set; }

    public async Task StartAsync(CancellationToken token)
    {
        try
        {
            var saved = await _file.LoadAsync(token).ConfigureAwait(false);
            if (saved.Settings == null) return;
            _state = saved;
            if (Settings.Enabled) await ConfigureAsync(Settings, token).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Error = ex.Message;
            _api.Log(_profileId + " · " + ex.Message, "Error");
        }
    }

    public async Task ConfigureAsync(ModpackSettings settings, CancellationToken token = default)
    {
        settings.Validate();
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_stopped, this);
            var next = _state with { Settings = settings };
            var previous = _server;
            // Bind before committing a port change so a failed bind keeps the existing link live.
            var server = settings.Enabled ? previous : null;
            if (settings.Enabled && (previous == null || Settings.Port != settings.Port))
                server = await ModpackEndpoint.StartAsync(settings.Port, ct => ReadAsync(ct), token).ConfigureAwait(false);
            try
            {
                if (next != _state) await _file.SaveAsync(next, token).ConfigureAwait(false);
            }
            catch
            {
                if (server != null && server != previous) await ModpackEndpoint.StopAsync(server).ConfigureAwait(false);
                throw;
            }

            _state = next;
            _server = server;
            _nextScan = 0;
            Error = null;
            if (previous != null && previous != server) await ModpackEndpoint.StopAsync(previous).ConfigureAwait(false);
        }
        finally { _gate.Release(); }
    }

    public async Task StopAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            _stopped = true;
            if (_server != null) await ModpackEndpoint.StopAsync(_server).ConfigureAwait(false);
            _server = null;
        }
        finally { _gate.Release(); }
    }

    public async Task<byte[]?> ReadAsync(CancellationToken token, bool force = false)
    {
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (!IsRunning) return null;
            // A group of players importing together should share a single disk scan.
            if (!force && Environment.TickCount64 < _nextScan) return _json;
            try
            {
                _json = await GenerateAsync(token).ConfigureAwait(false);
                Error = null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (Error != ex.Message) _api.Log(_profileId + " · " + ex.Message, "Error");
                Error = ex.Message;
                _json = null;
                ModCount = 0;
            }
            _nextScan = Environment.TickCount64 + 5000;
            return _json;
        }
        finally { _gate.Release(); }
    }

    private async Task<byte[]> GenerateAsync(CancellationToken token)
    {
        var profile = _api.Instances.GetProfileById(_profileId)
            ?? throw new InvalidOperationException(L("实例已移除。", "Instance removed."));
        var mods = await _api.Mods.GetModsAsync(profile, token).ConfigureAwait(false);
        var manifest = ModpackManifest.Create(profile, _modpackId, mods);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(manifest, JsonSerializerOptions.Web);
        var fingerprint = Convert.ToHexString(SHA256.HashData(bytes));
        if (_state.Fingerprint != fingerprint || string.IsNullOrEmpty(Version))
        {
            var next = new State(Settings, fingerprint, ModpackManifest.NextVersion(DateTime.Now, Version));
            await _file.SaveAsync(next, token).ConfigureAwait(false);
            _state = next;
        }
        ModCount = manifest.Mods.Length;
        return JsonSerializer.SerializeToUtf8Bytes(manifest with { ModpackVersion = Version! }, JsonSerializerOptions.Web);
    }
}
