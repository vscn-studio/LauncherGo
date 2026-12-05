using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Paths;
using LauncherGo.Services.Players;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace LauncherGo.Services;

internal sealed partial class RemoteControlService
{
    private sealed record NamedAction(string Action, string Name);
    private void MapInstanceHosting(RouteGroupBuilder group, Func<string, InstanceProfile> profile)
    {
        var operations = new LauncherMcpTools(services);
        group.MapGet("/packages", async (CancellationToken ct) =>
            (await Get<IServerPackageService>().GetServerDownloadEntriesAsync(ct))
            .Where(p => LauncherWorkspacePathHelper.IsCurrentPlatformPackage(p.FileName))
            .Select(p => new RemotePackage(p.FileName, p.Version, p.FileSize)).ToArray());
        group.MapPost("/packages/download", async (NamedAction request, CancellationToken ct) =>
        {
            await operations.DownloadPackage(request.Name, ct);
            return true;
        });
        group.MapPost("/packages/import", async (HttpRequest request, string fileName, CancellationToken ct) =>
        {
            if (!LauncherWorkspacePathHelper.IsCurrentPlatformPackage(fileName)) throw new ArgumentException("Select a server package for the host platform.");
            await ImportUpload(request, fileName, path => Get<IServerPackageService>().ImportServerPackageAsync(path,
                Get<ILauncherPreferencesService>().Load().ServerDirectory, ct), ct);
            return true;
        }).WithMetadata(new UploadLimit(2L << 30));

        var instances = group.MapGroup("/instances/{id}");
        MapProfileMaintenance(instances, profile);
        instances.MapGet("/settings", (string id, CancellationToken ct) => ReadGameSettings(profile(id), ct));
        instances.MapPost("/settings", async (string id, RemoteGameChanges request, CancellationToken ct) =>
        {
            var current = await ReadGameSettings(profile(id), ct);
            CheckRevision(current.Revision, request.Revision);
            await operations.UpdateConfig(id, ct, request.Server, request.World, request.Rules);
            return true;
        });
        instances.MapGet("/autostart", (string id) =>
        {
            var p = profile(id);
            var prefs = Get<ILauncherPreferencesService>().Load();
            return prefs.AutoStartServerOnLaunch && prefs.AutoStartServerProfileIds.Contains(p.Id, StringComparer.OrdinalIgnoreCase);
        });
        instances.MapPost("/autostart", (string id, [Microsoft.AspNetCore.Mvc.FromBody] bool enabled) =>
        {
            var p = profile(id);
            var preferences = Get<ILauncherPreferencesService>();
            var prefs = preferences.Load();
            prefs.SetInstanceAutoStart(p.Id, enabled);
            preferences.Save(prefs);
            return true;
        });
        instances.MapPost("/schedule", async (string id, RemoteRevision<AutomationSettings> request, CancellationToken ct) =>
        {
            var p = profile(id);
            var saved = await Get<AutomationSettingsService>().TryEditAsync(p, request.Revision, current =>
            {
                var next = request.Value;
                next.AutomationScripts = current.AutomationScripts;
                next.AutomationScriptsEnabled = current.AutomationScriptsEnabled;
                next.TimeWindows = [];
                return next;
            }, ct);
            if (!saved) throw new BadHttpRequestException("The schedule changed. Reopen it before saving.", 409);
            await Get<IAutomationService>().ReloadAsync(ct);
            return true;
        });
        instances.MapGet("/schedule", async (string id, CancellationToken ct) =>
        {
            var snapshot = await Get<AutomationSettingsService>().LoadRevisionAsync(profile(id), ct);
            snapshot.Value.AutomationScripts = [];
            snapshot.Value.AutomationScriptsEnabled = false;
            return snapshot;
        });
        MapSaveRoutes(instances, profile, operations);
        instances.MapPost("/mods/import", async (string id, HttpRequest request, string fileName, CancellationToken ct) =>
        {
            var p = profile(id);
            if (!fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Select a mod ZIP.");
            await ImportUpload(request, fileName, path => Get<IInstanceModService>().ImportModZipAsync(p, path, ct), ct);
            return true;
        }).WithMetadata(new UploadLimit(512L << 20));
        instances.MapGet("/mods/releases", async (string id, string modId, CancellationToken ct) =>
        {
            if (!(await Get<IInstanceModService>().GetInventoryAsync(profile(id), ct)).Any(m => m.ModId.Equals(modId, StringComparison.OrdinalIgnoreCase)))
                throw new KeyNotFoundException();
            return await Get<IModUpdateService>().GetReleasesAsync(modId, ct);
        });
        instances.MapPost("/mods/action", async (string id, RemoteModAction request, CancellationToken ct) =>
        {
            switch (request.Action)
            {
                case "enable": case "disable": await operations.SetModEnabled(id, request.ModId, request.Action == "enable", ct, request.Version); break;
                case "update":
                    var p = profile(id);
                    var mods = Get<IInstanceModService>();
                    var matches = (await mods.GetModsAsync(p, ct)).Where(m => m.ModId.Equals(request.ModId, StringComparison.OrdinalIgnoreCase) && m.Version == request.Version).ToArray();
                    if (matches is not [var installed]) throw new ArgumentException("Select a single installed mod.");
                    var releases = await Get<IModUpdateService>().GetReleasesAsync(installed.ModId, ct);
                    var release = releases.FirstOrDefault(r => r.Version == request.TargetVersion && r.FileName == request.ReleaseFile) ?? throw new KeyNotFoundException();
                    await mods.UpdateModAsync(p, installed, release.DownloadUrl, ct, release.Version);
                    break;
                case "remove": await operations.DeleteMod(id, request.ModId, ct, request.Version); break;
                default: throw new ArgumentException("Unknown mod action.");
            }
            return true;
        });
    }

    private void MapProfileMaintenance(RouteGroupBuilder instances, Func<string, InstanceProfile> profile)
    {
        RemoteRevision<RemoteInstanceSettings> Current(InstanceProfile p) =>
            Snapshot(new RemoteInstanceSettings(p.Name, new(p.Engine, p.Version, p.StratumBuild), p.HideStratumBanner));
        RemoteBuild[] Builds() => Get<IInstanceProfileService>().GetInstalledVersions().Select(v => new RemoteBuild(ServerEngine.Vanilla, v, ""))
            .Concat(Get<IStratumService>().GetBuilds().Select(b => new RemoteBuild(ServerEngine.Stratum, b.BaseVersion, b.Build))).ToArray();
        instances.MapGet("/engine", async (string id, CancellationToken ct) =>
            new RemoteEngineOptions(Current(profile(id)), Builds(), (await Get<IServerProcessService>().RefreshStatusAsync(id, ct)).IsRunning));
        instances.MapPost("/engine", async (string id, RemoteRevision<RemoteInstanceSettings> request, CancellationToken ct) =>
        {
            var current = Current(profile(id));
            CheckRevision(current.Revision, request.Revision);
            var next = request.Value;
            var name = InstanceName(next.Name);
            if (next.Build != current.Value.Build && !Builds().Contains(next.Build))
                throw new ArgumentException("Choose a server build installed on this host.");
            await Get<IStratumService>().SwitchAsync(id, next.Build.Engine, next.Build.Version, next.Build.Build, next.HideBanner, ct, name);
            return true;
        });
        instances.MapPost("/unregister", async (string id, CancellationToken ct) =>
        {
            using var lease = await InstanceStartLock.AcquireAsync([id], ct);
            var p = profile(id);
            if ((await Get<IServerProcessService>().RefreshStatusAsync(p.Id, ct)).IsRunning)
                throw new InvalidOperationException("Stop the instance before removing it.");
            var preferences = Get<ILauncherPreferencesService>();
            var prefs = preferences.Load();
            prefs.SetInstanceAutoStart(p.Id, false);
            preferences.Save(prefs);
            Get<IInstanceProfileService>().DeleteProfiles([p.Id], deleteData: false);
            await Get<IAutomationService>().ReloadAsync(CancellationToken.None);
            return true;
        });
    }

    private void MapSaveRoutes(RouteGroupBuilder instances, Func<string, InstanceProfile> profile, LauncherMcpTools operations)
    {
        instances.MapGet("/saves", async (string id, CancellationToken ct) =>
        {
            var p = profile(id);
            var saves = await Get<IInstanceSaveService>().GetSavesAsync(p, ct);
            var backups = InstanceSaveService.InstanceBackups(p);
            return new RemoteSaveList(saves.Select(s => new RemoteSave(s.FileName, s.SizeBytes, s.LastWriteTimeUtc,
                s.FullPath.Equals(p.ActiveSaveFile, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal), s.Exists)).ToArray(),
                backups.Select(f => new RemoteSave(f.Name, f.Length, f.LastWriteTimeUtc, false, true)).ToArray());
        });
        instances.MapPost("/saves/action", async (string id, NamedAction request, CancellationToken ct) =>
        {
            using var lease = await InstanceStartLock.AcquireAsync([id], ct);
            var p = profile(id);
            var running = (await Get<IServerProcessService>().RefreshStatusAsync(id, ct)).IsRunning;
            var saves = Get<IInstanceSaveService>();
            if (request.Action == "backup")
            {
                var file = $"launchergo-backup-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.vcdbs";
                if (running) await Get<IServerProcessService>().SendCommandAsync(id, "/genbackup " + file, ct);
                else await saves.BackupManagedActiveSaveAsync(p, file, 0, ct);
                return Results.Json(running ? "queued" : "completed");
            }
            if (running) throw new InvalidOperationException("Stop the instance before changing its saves.");
            switch (request.Action)
            {
                case "create": await operations.CreateSave(id, request.Name, ct); break;
                case "activate": await operations.ActivateSave(id, request.Name, ct); break;
                case "remove": await operations.DeleteSave(id, request.Name, ct); break;
                case "restore":
                    var backup = FindBackup(p, request.Name);
                    await CheckNewSave(p, backup.Name, ct);
                    var restored = await saves.ImportSaveAsync(p, backup.FullName, ct);
                    await saves.SetActiveSaveAsync(p, restored, ct);
                    break;
                default: throw new ArgumentException("Unknown save action.");
            }
            return Results.Json("completed");
        });
        instances.MapGet("/backups/download", (string id, string fileName) =>
            Results.File(FindBackup(profile(id), fileName).FullName, "application/octet-stream"));
        instances.MapPost("/saves/import", async (string id, HttpRequest request, string fileName, CancellationToken ct) =>
        {
            profile(id);
            if (!(fileName.EndsWith(".vcdbs", StringComparison.OrdinalIgnoreCase) || fileName.EndsWith(".vcdbs.zst", StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Select a .vcdbs or .vcdbs.zst save.");
            await ImportUpload(request, fileName, async path =>
            {
                using var lease = await InstanceStartLock.AcquireAsync([id], ct);
                var p = profile(id);
                if ((await Get<IServerProcessService>().RefreshStatusAsync(id, ct)).IsRunning) throw new InvalidOperationException("Stop the instance before importing a save.");
                await CheckNewSave(p, fileName, ct);
                await Get<IInstanceSaveService>().ImportSaveAsync(p, path, ct);
            }, ct);
            return true;
        }).WithMetadata(new UploadLimit(16L << 30));
    }

    private static FileInfo FindBackup(InstanceProfile profile, string name) =>
        InstanceSaveService.InstanceBackups(profile).FirstOrDefault(f => f.Name == name) ?? throw new KeyNotFoundException();

    private async Task CheckNewSave(InstanceProfile profile, string name, CancellationToken ct)
    {
        var fileName = name.EndsWith(".zst", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
        if ((await Get<IInstanceSaveService>().GetSavesAsync(profile, ct)).Any(s => s.Exists && s.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase)))
            throw new BadHttpRequestException("This save already exists. Choose it in the save list or import under another name.", 409);
    }

    private async Task<RemoteRevision<RemoteGameSettings>> ReadGameSettings(InstanceProfile profile, CancellationToken ct)
    {
        var config = Get<IInstanceServerConfigService>();
        var server = LauncherMcpTools.Fields(await config.LoadServerSettingsAsync(profile, ct));
        var world = await config.LoadWorldSettingsAsync(profile, ct);
        var fields = LauncherMcpTools.Fields(world);
        fields.Remove("saveFileLocation");
        fields.Remove("appliedPreset");
        var options = await config.LoadWorldOptionsAsync(profile, ct);
        var rules = options.Rules.Select(r => new RemoteGameRule(r.Definition.Key, r.Definition.LabelZh, r.Definition.LabelEn,
            r.Definition.Category, r.Value ?? "", r.Definition.Type.ToString(), r.Definition.Choices, r.Definition.OnlyDuringWorldCreate)).ToArray();
        var generated = !string.IsNullOrWhiteSpace(world.SaveFileLocation) &&
            new FileInfo(Path.GetFullPath(world.SaveFileLocation, profile.DirectoryPath)) is { Exists: true, Length: > 0 };
        return Snapshot(new RemoteGameSettings(server, fields, rules, options.PlayStyles.Select(s => s.Code).ToArray(), generated));
    }

    private static async Task ImportUpload(HttpRequest request, string fileName, Func<string, Task> import, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 220 || fileName.IndexOfAny(['/', '\\', ':']) >= 0 ||
            fileName.Any(char.IsControl) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || fileName.StartsWith('.') ||
            fileName.EndsWith('.') || fileName.EndsWith(' ')) throw new ArgumentException("Enter a plain file name.");
        var temp = Directory.CreateTempSubdirectory("launchergo-upload-");
        try
        {
            var path = Path.Combine(temp.FullName, fileName);
            await using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
            {
                await request.Body.CopyToAsync(stream, ct);
                if (stream.Length == 0) throw new ArgumentException("The uploaded file is empty.");
            }
            await import(path);
        }
        finally { temp.Delete(true); }
    }
}
