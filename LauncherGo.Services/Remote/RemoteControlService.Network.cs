using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace LauncherGo.Services;

internal sealed partial class RemoteControlService
{
    private T Get<T>() where T : notnull => services.GetRequiredService<T>();
    private static RemoteRevision<T> Snapshot<T>(T value) =>
        new(Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value))), value);
    private static void CheckRevision(string current, string expected)
    {
        if (current != expected) throw new BadHttpRequestException("The host configuration changed. Reopen it before saving.", 409);
    }

    private sealed record NewFrp(string Name, string Program);
    private sealed record ServiceAction(string Action, string? Version = null);

    private void MapHostServices(RouteGroupBuilder group)
    {
        var frp = group.MapGroup("/frp");
        IFrpService Frp() => Get<IFrpService>();
        FrpProfile Profile(Guid id) => Frp().GetProfiles().FirstOrDefault(p => p.Id == id) ?? throw new KeyNotFoundException();
        string ConfigPath(Guid id)
        {
            var path = Profile(id).ConfigPath;
            if (string.IsNullOrWhiteSpace(path)) throw new InvalidOperationException("This FRP profile has no configuration file.");
            return Frp().ResolvePath(path);
        }
        string CheckProgram(string program)
        {
            var basename = Path.GetFileName(program);
            if (!(OperatingSystem.IsWindows() ? new[] { "frpc.exe", "frps.exe" } : ["frpc", "frps"])
                .Contains(basename, OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal) ||
                !File.Exists(Frp().ResolvePath(program)))
                throw new ArgumentException("Choose the path of an installed frpc or frps on the host.");
            return program;
        }
        frp.MapGet("", () => Frp().GetProfiles().Select(p => new RemoteFrpProfile(p, Frp().GetCurrentStatus(p.Id))).ToArray());
        frp.MapPost("/import", async (HttpRequest request, string fileName, CancellationToken ct) =>
        {
            if (Path.GetExtension(fileName).ToLowerInvariant() is not (".toml" or ".ini" or ".json" or ".yml" or ".yaml" or ".conf" or ".cfg"))
                throw new ArgumentException("Select an FRP configuration file.");
            var service = Frp();
            await ImportUpload(request, fileName, async path =>
            {
                var content = await ReadConfig(path, ct);
                if (content.Contains('\0')) throw new InvalidDataException("Select a text configuration file.");
                var folder = service.ResolvePath(Path.Combine("configs", "imports", Guid.NewGuid().ToString("N")));
                Directory.CreateDirectory(folder);
                var destination = Path.Combine(folder, fileName);
                try
                {
                    File.Copy(path, destination);
                    service.AddProfile(Path.GetFileNameWithoutExtension(fileName), destination);
                }
                catch
                {
                    File.Delete(destination);
                    Directory.Delete(folder);
                    throw;
                }
            }, ct);
            return true;
        }).WithMetadata(new UploadLimit(MaxConfigBytes));
        frp.MapPost("", async (NewFrp request, CancellationToken ct) =>
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(request.Name);
            var service = Frp();
            var program = request.Program.Trim();
            if (program.Length > 0) CheckProgram(program);
            var profile = service.AddProfile(request.Name);
            try { if (program.Length > 0) service.UpdateProfile(profile, profile with { ExecutablePath = program }); }
            catch { await service.RemoveProfileAsync(profile.Id, CancellationToken.None); throw; }
            return true;
        });
        frp.MapPost("/{id:guid}/settings", (Guid id, RemoteFrpChange request) =>
        {
            var profile = Profile(id);
            if (profile != request.Original) throw new BadHttpRequestException("The FRP profile has changed. Reopen it before saving.", 409);
            var program = request.Program?.Trim() ?? profile.ExecutablePath;
            if (program != profile.ExecutablePath) CheckProgram(program);
            Frp().UpdateProfile(profile, profile with { Name = request.Name.Trim(), AutoStart = request.AutoStart, ExecutablePath = program });
            return true;
        });
        frp.MapGet("/{id:guid}/config", async (Guid id, CancellationToken ct) => Snapshot(await ReadConfig(ConfigPath(id), ct)));
        frp.MapPost("/{id:guid}/config", async (Guid id, RemoteRevision<string> request, CancellationToken ct) =>
        {
            var path = ConfigPath(id);
            var original = await ReadConfig(path, ct);
            CheckRevision(Snapshot(original).Revision, request.Revision);
            if (System.Text.Encoding.UTF8.GetByteCount(request.Value) > MaxConfigBytes) throw new ArgumentException("FRP configuration exceeds 512 KiB.");
            Frp().UpdateConfigFile(path, original, request.Value);
            return true;
        });
        frp.MapPost("/{id:guid}/action", async (Guid id, ServiceAction request, CancellationToken ct) =>
        {
            var service = Frp();
            Profile(id);
            switch (request.Action)
            {
                case "start": await service.StartAsync(id, ct); break;
                case "stop": await service.StopAsync(id, ct); break;
                case "restart": await service.StopAsync(id, ct); await service.StartAsync(id, ct); break;
                case "remove": await service.RemoveProfileAsync(id, ct); break;
                default: throw new ArgumentException("Unknown FRP action.");
            }
            return true;
        });

        var easy = group.MapGroup("/easytier");
        easy.MapGet("", () =>
        {
            var room = Get<IEasyTierService>();
            var prefs = Get<ILauncherPreferencesService>().Load();
            return new RemoteEasyTier(Snapshot(new RemoteEasyTierSettings(prefs.EasyTier, prefs.AutoStartEasyTierOnLaunch)),
                room.GetCurrentStatus(), File.Exists(room.CoreExecutablePath), File.Exists(room.CliExecutablePath));
        });
        easy.MapPost("/settings", (RemoteRevision<RemoteEasyTierSettings> request) =>
        {
            var preferences = Get<ILauncherPreferencesService>();
            var prefs = preferences.Load();
            CheckRevision(Snapshot(new RemoteEasyTierSettings(prefs.EasyTier, prefs.AutoStartEasyTierOnLaunch)).Revision, request.Revision);
            var room = request.Value.Room;
            if (string.IsNullOrWhiteSpace(room.RoomPrefix) || room.RoomPrefix.Contains('-') || room.GamePort is < 1 or > 65535 ||
                !IPAddress.TryParse(room.Ipv4Address, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork ||
                room.Ipv4Address.Split('.').Length != 4 || string.IsNullOrWhiteSpace(room.NetworkName) != string.IsNullOrWhiteSpace(room.NetworkSecret))
                throw new ArgumentException("Check the EasyTier prefix, IPv4, port and network credentials.");
            prefs.EasyTier = room;
            prefs.AutoStartEasyTierOnLaunch = request.Value.AutoStart;
            preferences.Save(prefs);
            return true;
        });
        easy.MapPost("/action", async (ServiceAction request, CancellationToken ct) =>
        {
            var room = Get<IEasyTierService>();
            switch (request.Action)
            {
                case "start": await room.StartAsync(ct); break;
                case "stop": await room.StopAsync(TimeSpan.FromSeconds(10), ct); break;
                case "restart": await room.StopAsync(TimeSpan.FromSeconds(10), ct); await room.StartAsync(ct); break;
                default: throw new ArgumentException("Unknown EasyTier action.");
            }
            return true;
        });

        easy.MapPost("/import", async (NamedAction request, CancellationToken ct) =>
        {
            if (request.Action is not ("core" or "cli")) throw new ArgumentException("Unknown EasyTier component.");
            var name = "easytier-" + request.Action + (OperatingSystem.IsWindows() ? ".exe" : "");
            if (!Path.IsPathFullyQualified(request.Name) || !Path.GetFileName(request.Name).Equals(name,
                    OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                throw new ArgumentException("Enter the absolute path to " + name + " on the host.");
            var room = Get<IEasyTierService>();
            if (request.Action == "core") await room.ImportCoreExecutableAsync(request.Name, ct);
            else await room.ImportCliExecutableAsync(request.Name, ct);
            return true;
        });

        var extensions = group.MapGroup("/extensions");
        IExtensionManager Manager() => Get<IExtensionManager>();
        extensions.MapGet("", () => Manager().GetInstalled().Select(e =>
            new RemoteExtension(e.Id, e.Name, e.Version, e.Description, e.Enabled, e.IsRunning, e.Error)).ToArray());
        extensions.MapGet("/catalog", async (CancellationToken ct) =>
        {
            var catalog = await Manager().GetOnlineCatalogAsync(ct);
            return new RemoteExtensionCatalog(catalog.Entries.Select(e => new RemoteCatalogExtension(e.Id, e.Name, e.Version, e.Description)).ToArray(), catalog.IsPartial);
        });
        extensions.MapGet("/{id}/logs", (string id) => Manager().GetLogs().Where(l => l.ExtensionId == id).TakeLast(100)
            .Select(l => new RemoteExtensionLog(l.Timestamp, l.Level, l.Message.Length <= 2000 ? l.Message : l.Message[..2000] + "…")).ToArray());
        extensions.MapPost("/{id}/action", async (string id, ServiceAction request, CancellationToken ct) =>
        {
            var manager = Manager();
            if (request.Action == "install")
            {
                var entry = (await manager.GetOnlineCatalogAsync(ct)).Entries.FirstOrDefault(e => e.Id == id) ?? throw new KeyNotFoundException();
                if (entry.Version != request.Version) throw new BadHttpRequestException("The catalog version changed. Refresh the catalog.", 409);
                await manager.InstallFromCatalogAsync(entry, ct);
            }
            else
            {
                if (!manager.GetInstalled().Any(e => e.Id == id)) throw new KeyNotFoundException();
                switch (request.Action)
                {
                    case "enable": case "disable": await manager.SetEnabledAsync(id, request.Action == "enable", ct); break;
                    case "restart": await manager.RestartAsync(id, ct); break;
                    case "remove": await manager.RemoveAsync(id, ct); break;
                    default: throw new ArgumentException("Unknown extension action.");
                }
            }
            return true;
        });
    }

    private const int MaxConfigBytes = 512 * 1024;
    private static async Task<string> ReadConfig(string path, CancellationToken token)
    {
        if (new FileInfo(path).Length > MaxConfigBytes) throw new ArgumentException("FRP configuration exceeds 512 KiB.");
        return await File.ReadAllTextAsync(path, token);
    }
}
