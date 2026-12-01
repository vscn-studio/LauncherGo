using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class InstanceModServiceTests
{
    [Fact]
    public async Task GameAssemblyReferencesIdentifyLegacyNamesButSharedNamesStayAmbiguous()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-config-references-");
        try
        {
            var config = root.CreateSubdirectory("ModConfig");
            foreach (var file in new[] { "historical.json", "both.json", "library.json" })
                await File.WriteAllTextAsync(Path.Combine(config.FullName, file), "{}");
            foreach (var id in new[] { "first", "second" })
            {
                var package = root.CreateSubdirectory("Mods/" + id);
                await File.WriteAllTextAsync(Path.Combine(package.FullName, "modinfo.json"), $$"""{"modid":"{{id}}"}""");
                WriteAssembly(Path.Combine(package.FullName, "mod.dll"), "VintagestoryAPI",
                    id == "first" ? ["ModConfig/historical.json", "both.json"] : ["both.json"]);
                WriteAssembly(Path.Combine(package.FullName, "library.dll"), "System.Runtime", ["library.json"]);
            }
            var files = await new InstanceModService(new StubServerConfigService()).GetConfigurationFilesAsync(new() { DirectoryPath = root.FullName });
            Assert.Equal("first", files.Single(f => f.Name == "historical.json").Owner?.ModId);
            Assert.Null(files.Single(f => f.Name == "both.json").Owner);
            Assert.Null(files.Single(f => f.Name == "library.json").Owner);
        }
        finally { root.Delete(recursive: true); }
    }

    private static void WriteAssembly(string path, string reference, string[] literals)
    {
        var metadata = new MetadataBuilder();
        var name = metadata.GetOrAddString(Path.GetFileNameWithoutExtension(path));
        metadata.AddModule(0, name, metadata.GetOrAddGuid(Guid.NewGuid()), default, default);
        metadata.AddAssembly(name, new Version(1, 0), default, default, 0, AssemblyHashAlgorithm.None);
        metadata.AddAssemblyReference(metadata.GetOrAddString(reference), new Version(1, 0), default, default, 0, default);
        foreach (var literal in literals) metadata.GetOrAddUserString(literal);
        var image = new BlobBuilder();
        new ManagedPEBuilder(new PEHeaderBuilder(), new MetadataRootBuilder(metadata), new BlobBuilder()).Serialize(image);
        File.WriteAllBytes(path, image.ToArray());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PackagedConfigPathIdentifiesOwnerWithoutChangingTheFile(bool zipped)
    {
        var root = Directory.CreateTempSubdirectory("launchergo-mod-defaults-");
        try
        {
            var profile = new InstanceProfile { DirectoryPath = root.FullName };
            var mods = root.CreateSubdirectory("Mods");
            var source = root.CreateSubdirectory(zipped ? "source/wrapped" : "Mods/kit");
            await File.WriteAllTextAsync(Path.Combine(source.FullName, "modinfo.json"), """{"modid":"kit","name":"Server Kit"}""");
            var template = Path.Combine(source.CreateSubdirectory("ModConfig/shared").FullName, "limits.jsonc");
            await File.WriteAllTextAsync(template, "// 默认\r\n{}", System.Text.Encoding.Unicode);
            if (zipped) ZipFile.CreateFromDirectory(source.Parent!.FullName, Path.Combine(mods.FullName, "kit.zip"));
            var active = Path.Combine(root.CreateSubdirectory("ModConfig/shared").FullName, "limits.jsonc");
            await File.WriteAllTextAsync(active, "edited");

            var service = new InstanceModService(new StubServerConfigService());
            var file = Assert.Single(await service.GetConfigurationFilesAsync(profile));
            Assert.Equal("Server Kit", file.Owner?.Name);
            Assert.Equal("limits.jsonc", file.Name);
            Assert.Equal("edited", await File.ReadAllTextAsync(active));
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public async Task VersionedAndSideSpecificNamesMatchAndUnrelatedFilesRemainUnassigned()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-generated-config-");
        try
        {
            var profile = new InstanceProfile { DirectoryPath = root.FullName };
            var mod = root.CreateSubdirectory("Mods/kit");
            await File.WriteAllTextAsync(Path.Combine(mod.FullName, "modinfo.json"), """{"modid":"kit","name":"Server Kit"}""");
            var schema = Path.Combine(mod.CreateSubdirectory("assets/kit/config").FullName, "kit.json");
            await File.WriteAllTextAsync(schema, """{"settings":[]}""");
            var dir = root.CreateSubdirectory("ModConfig");
            var generated = Path.Combine(dir.FullName, "kitConfigV3.json");
            var client = Path.Combine(dir.FullName, "kitClient.json");
            var unknown = Path.Combine(dir.FullName, "unrelated.ini");
            await File.WriteAllTextAsync(generated, "{}");
            await File.WriteAllTextAsync(client, "{}");
            await File.WriteAllTextAsync(unknown, "keep=true");

            var service = new InstanceModService(new StubServerConfigService());
            var files = await service.GetConfigurationFilesAsync(profile);
            var owned = Assert.Single(files, f => f.FullPath == generated);
            var unidentified = Assert.Single(files, f => f.FullPath == unknown);
            Assert.Equal("kit", owned.Owner?.ModId);
            Assert.Equal("kit", Assert.Single(files, f => f.FullPath == client).Owner?.ModId);
            Assert.Null(unidentified.Owner);
            Assert.True(File.Exists(generated));
            Assert.True(File.Exists(schema));
            Assert.Equal("keep=true", await File.ReadAllTextAsync(unknown));
            await service.DeleteConfigurationFileAsync(profile, unidentified);
            Assert.False(File.Exists(unknown));
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public async Task GetModsAsync_DoesNotTreatInvalidFolderNameAsModId()
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-mod-invalid-");
        try
        {
            var modsPath = Directory.CreateDirectory(Path.Combine(directory.FullName, "Mods"));
            var authPath = Directory.CreateDirectory(Path.Combine(modsPath.FullName, "ServerAuth-1.1.0"));
            await File.WriteAllTextAsync(Path.Combine(authPath.FullName, "modinfo.json"),
                """{"name":"ServerAuth","version":"1.1.0"}""");
            Directory.CreateDirectory(Path.Combine(modsPath.FullName, "Other-1.0"));

            var service = new InstanceModService(new StubServerConfigService());
            var mods = await service.GetModsAsync(new InstanceProfile { DirectoryPath = directory.FullName });

            Assert.Equal(2, mods.Count);
            Assert.All(mods, mod =>
            {
                Assert.Equal(string.Empty, mod.ModId);
                Assert.Equal("InvalidMetadata", mod.Status);
                Assert.False(mod.IsDuplicate);
            });
            Assert.Contains(mods, mod => mod.Name == "ServerAuth-1.1.0");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task GetModsAsync_ReadsPascalCaseModMetadataFields()
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-mod-metadata-");
        try
        {
            var modDirectory = Directory.CreateDirectory(Path.Combine(directory.FullName, "Mods", "clayworks"));
            await File.WriteAllTextAsync(
                Path.Combine(modDirectory.FullName, "modinfo.json"),
                """
                {
                  "Type": "content",
                  "TextureSize": 32,
                  "Name": "Clayworks",
                  "IconPath": "art/brand.png",
                  "Version": "0.6.0",
                  "Side": "Server",
                  "NetworkVersion": null,
                  "ModID": "clayworks",
                  "Dependencies": [
                    { "ModID": "game", "Version": "1.20.0" }
                  ]
                }
                """);

            var art = Directory.CreateDirectory(Path.Combine(modDirectory.FullName, "art"));
            await File.WriteAllBytesAsync(Path.Combine(art.FullName, "brand.png"), []);

            var service = new InstanceModService(new StubServerConfigService());
            var mods = await service.GetModsAsync(new InstanceProfile { DirectoryPath = directory.FullName });

            var mod = Assert.Single(mods);
            Assert.Equal("Clayworks", mod.Name);
            Assert.Equal("art/brand.png", mod.IconAssetPath);
            Assert.Equal("clayworks", mod.ModId);
            Assert.Equal("0.6.0", mod.Version);
            Assert.Equal("Server", mod.Side);
            var dependency = Assert.Single(mod.Dependencies);
            Assert.Equal("game", dependency.ModId);
            Assert.Equal("1.20.0", dependency.Version);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task GetModsAsync_AcceptsTrailingCommasAndCommentsInModInfo()
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-mod-lenient-metadata-");
        try
        {
            var modDirectory = Directory.CreateDirectory(Path.Combine(directory.FullName, "Mods", "legacy-mod"));
            await File.WriteAllTextAsync(
                Path.Combine(modDirectory.FullName, "modinfo.json"),
                """
                {
                  // Older mods sometimes leave a comma after the final field.
                  "modid": "legacy-mod",
                  "name": "Legacy Mod",
                  "version": 3.1,
                }
                """);

            var service = new InstanceModService(new StubServerConfigService());
            var mods = await service.GetModsAsync(new InstanceProfile { DirectoryPath = directory.FullName });

            var mod = Assert.Single(mods);
            Assert.Equal("legacy-mod", mod.ModId);
            Assert.Equal("Legacy Mod", mod.Name);
            Assert.Equal("3.1", mod.Version);
            Assert.Equal("OK", mod.Status);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ImportModsAsync_ImportsZipFilesAndModDirectories()
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-mod-import-");
        try
        {
            var source = Directory.CreateDirectory(Path.Combine(directory.FullName, "incoming"));
            var modFolder = Directory.CreateDirectory(Path.Combine(source.FullName, "folder-mod"));
            await File.WriteAllTextAsync(
                Path.Combine(modFolder.FullName, "modinfo.json"),
                "{\"modid\":\"foldermod\",\"version\":\"1.0.0\"}");
            var assets = Directory.CreateDirectory(Path.Combine(modFolder.FullName, "assets"));
            await File.WriteAllTextAsync(Path.Combine(assets.FullName, "content.json"), "{}");

            var zipPath = Path.Combine(source.FullName, "zip-mod.zip");
            using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                var entry = archive.CreateEntry("modinfo.json");
                await using var writer = new StreamWriter(entry.Open());
                await writer.WriteAsync("{\"modid\":\"zipmod\",\"version\":\"2.0.0\"}");
            }

            await File.WriteAllTextAsync(Path.Combine(source.FullName, "not-a-mod.zip"), "not a zip");

            var service = new InstanceModService(new StubServerConfigService());
            var imported = await service.ImportModsAsync(
                new InstanceProfile { DirectoryPath = directory.FullName },
                [modFolder.FullName, zipPath]);

            Assert.Equal(2, imported.Count);
            Assert.Contains(imported, mod => mod.ModId == "foldermod");
            Assert.Contains(imported, mod => mod.ModId == "zipmod");
            Assert.True(File.Exists(Path.Combine(directory.FullName, "Mods", "zipmod-2.0.0.zip")));
            Assert.True(Directory.Exists(Path.Combine(directory.FullName, "Mods", "foldermod-1.0.0")));
            Assert.True(File.Exists(Path.Combine(directory.FullName, "Mods", "foldermod-1.0.0", "assets", "content.json")));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ImportModsAsync_ReplacesMatchingModButRejectsDifferentModWithSameName()
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-mod-replace-");
        try
        {
            var incoming = Directory.CreateDirectory(Path.Combine(directory.FullName, "incoming"));
            var profile = new InstanceProfile { DirectoryPath = directory.FullName };
            var service = new InstanceModService(new StubServerConfigService());
            var first = Path.Combine(incoming.FullName, "first.zip");
            var replacement = Path.Combine(incoming.FullName, "replacement.zip");
            var conflict = Path.Combine(incoming.FullName, "conflict.zip");
            CreateModZip(first, "same", "Shared Name", "1.0", "first");
            CreateModZip(replacement, "same", "Shared Name", "1.0", "replacement");
            CreateModZip(conflict, "other", "Shared Name", "1.0", "other");

            await service.ImportModsAsync(profile, [first]);
            await service.ImportModsAsync(profile, [replacement]);

            var installedPath = Path.Combine(directory.FullName, "Mods", "Shared Name-1.0.zip");
            using (var archive = ZipFile.OpenRead(installedPath))
            using (var reader = new StreamReader(archive.GetEntry("marker.txt")!.Open()))
                Assert.Equal("replacement", await reader.ReadToEndAsync());

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.ImportModsAsync(profile, [conflict]));
            var installed = Assert.Single(await service.GetModsAsync(profile));
            Assert.Equal("same", installed.ModId);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static void CreateModZip(string path, string modId, string name, string version, string marker)
    {
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        using (var writer = new StreamWriter(archive.CreateEntry("modinfo.json").Open()))
            writer.Write(System.Text.Json.JsonSerializer.Serialize(new { modid = modId, name, version }));
        using (var writer = new StreamWriter(archive.CreateEntry("marker.txt").Open()))
            writer.Write(marker);
    }

    [Fact]
    public async Task NormalizeModNamesAsync_RenamesZipAndFolderFromMetadata()
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-mod-rename-");
        try
        {
            var mods = Directory.CreateDirectory(Path.Combine(directory.FullName, "Mods"));
            var folder = Directory.CreateDirectory(Path.Combine(mods.FullName, "old-folder"));
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "modinfo.json"),
                "{\"modid\":\"folder\",\"name\":\"Folder Mod\",\"version\":\"1.2.0\"}");
            var zipPath = Path.Combine(mods.FullName, "old.zip");
            using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                var entry = archive.CreateEntry("modinfo.json");
                await using var writer = new StreamWriter(entry.Open());
                await writer.WriteAsync("{\"modid\":\"zip\",\"name\":\"Zip Mod\",\"version\":\"2.3.0\"}");
            }

            var service = new InstanceModService(new StubServerConfigService());
            var renamed = await service.NormalizeModNamesAsync(new InstanceProfile { DirectoryPath = directory.FullName });

            Assert.Equal(2, renamed);
            Assert.True(Directory.Exists(Path.Combine(mods.FullName, "Folder Mod-1.2.0")));
            Assert.True(File.Exists(Path.Combine(mods.FullName, "Zip Mod-2.3.0.zip")));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task GetModsAsync_ReadsInstallDetailsAndOnlyAssociatedTextConfigurations()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-mod-details-");
        try
        {
            var mod = root.CreateSubdirectory("Mods/ore");
            var manifest = Path.Combine(mod.FullName, "modinfo.json");
            await File.WriteAllTextAsync(manifest, """{"modid":"ore","name":"矿石","version":"1.2","authors":["test"]}""");
            var configs = root.CreateSubdirectory("ModConfig");
            var nested = configs.CreateSubdirectory("ore/client");
            foreach (var name in new[] { "ore-server.json", "OreSettings.json", "moreores.json", "o.json" })
                await File.WriteAllTextAsync(Path.Combine(configs.FullName, name), "{}");
            await File.WriteAllTextAsync(Path.Combine(nested.FullName, "options.toml"), "on=true");
            await File.WriteAllBytesAsync(Path.Combine(nested.FullName, "texture.png"), [1]);

            var service = new InstanceModService(new StubServerConfigService());
            var actual = Assert.Single(await service.GetModsAsync(new InstanceProfile { DirectoryPath = root.FullName }));
            Assert.Equal(new FileInfo(manifest).Length, actual.SizeBytes);
            Assert.NotNull(actual.AddedAt);
            Assert.NotNull(actual.UpdatedAt);
            Assert.Contains("矿石", actual.MetadataJson);
            Assert.Equal(new[] { "options.toml", "ore-server.json", "OreSettings.json" },
                actual.ConfigFiles.Select(Path.GetFileName).Order(StringComparer.OrdinalIgnoreCase));
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public async Task SwitchingAndDeletingOneVersionPreservesOtherVersionsDisabledState()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-mod-versions-");
        try
        {
            var profile = new InstanceProfile { DirectoryPath = root.FullName, SaveDirectory = root.CreateSubdirectory("Saves").FullName };
            await File.WriteAllTextAsync(Path.Combine(root.FullName, "serverconfig.json"),
                """{"WorldConfig":{"DisabledMods":["ore"]}}""");
            foreach (var version in new[] { "1.0", "2.0" })
            {
                var folder = root.CreateSubdirectory("Mods/ore-" + version);
                await File.WriteAllTextAsync(Path.Combine(folder.FullName, "modinfo.json"),
                    $$"""{"modid":"ore","version":"{{version}}"}""");
            }
            var service = new InstanceModService(new InstanceServerConfigService());
            await service.SetModEnabledAsync(profile, "ore", "1.0", true);
            var mods = await service.GetModsAsync(profile);
            var first = Assert.Single(mods, m => m.Version == "1.0");
            Assert.False(first.IsDisabled);
            Assert.True(Assert.Single(mods, m => m.Version == "2.0").IsDisabled);
            await service.SetModEnabledAsync(profile, "ore", "1.0", false);
            Assert.All(await service.GetModsAsync(profile), m => Assert.True(m.IsDisabled));
            await service.DeleteModsAsync(profile, [first]);
            Assert.True(Assert.Single(await service.GetModsAsync(profile)).IsDisabled);
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public void ExtractModDirectory_FindsWrappedModRoot()
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-mod-update-folder-");
        try
        {
            var zipPath = Path.Combine(directory.FullName, "update.zip");
            using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                using (var writer = new StreamWriter(archive.CreateEntry("release/My Mod/modinfo.json").Open()))
                    writer.Write("{\"modid\":\"mymod\",\"name\":\"My Mod\",\"version\":\"2.0\"}");
                using (var asset = new StreamWriter(archive.CreateEntry("release/My Mod/data.txt").Open()))
                    asset.Write("updated");
            }

            var root = InstanceModService.ExtractModDirectory(zipPath,
                Path.Combine(directory.FullName, "extracted"), "mymod");

            Assert.Equal("My Mod", Path.GetFileName(root));
            Assert.Equal("updated", File.ReadAllText(Path.Combine(root, "data.txt")));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class StubServerConfigService : IInstanceServerConfigService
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
            Task.FromResult("{}");

        public Task SaveRawJsonAsync(InstanceProfile profile, string json, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task ImportRawJsonAsync(InstanceProfile profile, string jsonFilePath, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
