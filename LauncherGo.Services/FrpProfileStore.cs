using System.Diagnostics;
using LauncherGo.PluginSdk.Hosting;
using System.Text.Json;
using System.Text.RegularExpressions;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services;

internal sealed class FrpProfileStore(string root, Func<LauncherPreferences> loadLegacy, Action? migrated = null)
{
    private string IndexPath => Path.Combine(root, "profiles.json");
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private static readonly Regex ConfigArgument = new("""(?<!\S)(?:-c|--config)(?:\s+|=)(?:"(?<path>[^"]+)"|(?<path>\S+))""");

    public IReadOnlyList<FrpProfile> Read()
    {
        if (File.Exists(IndexPath)) return ReadIndex();
        using var guard = BackgroundHostFiles.AcquireHost(root);
        if (File.Exists(IndexPath)) return ReadIndex();
        return Initialize();
    }

    public FrpProfile Add(string name, string? configPath)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidDataException(ServiceMessages.Get("FrpProfileStoreEnterAConfigurationName"));
        if (configPath != null && !File.Exists(configPath)) throw new FileNotFoundException(ServiceMessages.Get("FrpProfileStoreConfigurationFileNotFound"), configPath);
        var id = Guid.NewGuid();
        var program = string.Equals(Path.GetFileNameWithoutExtension(configPath), "frps", StringComparison.OrdinalIgnoreCase) ? "frps" : "frpc";
        if (OperatingSystem.IsWindows()) program += ".exe";
        var siblingProgram = configPath == null ? null : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(configPath))!, program);
        var profile = new FrpProfile { Id = id, Name = name.Trim(), ExecutablePath = File.Exists(siblingProgram) ? siblingProgram : program,
            ConfigPath = configPath == null ? Path.Combine("configs", id.ToString("N") + ".toml") : Path.GetFullPath(configPath) };
        var managedPath = Resolve(profile.ConfigPath);
        Change(profiles =>
        {
            if (configPath == null)
                ServerConfigFileIO.WriteAllTextAtomic(managedPath, "# FRP\n");
            profiles.Add(profile);
            try { Write(profiles); }
            catch { if (configPath == null) File.Delete(managedPath); throw; }
        });
        return profile;
    }

    public void Update(FrpProfile original, FrpProfile updated)
    {
        if (original.Id != updated.Id || string.IsNullOrWhiteSpace(updated.Name) || string.IsNullOrWhiteSpace(updated.ExecutablePath))
            throw new InvalidDataException(ServiceMessages.Get("FrpProfileStoreEnterTheConfigurationNameAndExecutable"));
        Change(profiles =>
        {
            int index = profiles.FindIndex(p => p.Id == original.Id);
            if (index < 0 || profiles[index] != original)
                throw new IOException(ServiceMessages.Get("FrpProfileStoreAnotherWindowChangedThisStartupConfigurationReopen"));
            profiles[index] = updated;
            Write(profiles);
        });
    }

    public void Remove(Guid id) => Change(profiles =>
    {
        if (profiles.RemoveAll(p => p.Id == id) > 0) Write(profiles);
    });

    public string Resolve(string path) => Path.GetFullPath(path, root);

    public string? ClientTomlForLaunch(FrpProfile profile, ProcessStartInfo launch)
    {
        if (!Path.GetFileNameWithoutExtension(launch.FileName).Equals("frpc", StringComparison.OrdinalIgnoreCase)
            || !Path.GetExtension(profile.ConfigPath).Equals(".toml", StringComparison.OrdinalIgnoreCase)) return null;
        var flag = ConfigArgument.Matches(launch.Arguments).LastOrDefault();
        if (flag == null) return null;
        var selected = Resolve(profile.ConfigPath);
        var argument = Path.GetFullPath(flag.Groups["path"].Value, launch.WorkingDirectory);
        return string.Equals(selected, argument, OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) ? selected : null;
    }

    private void Change(Action<List<FrpProfile>> action)
    {
        using var guard = BackgroundHostFiles.AcquireHost(root);
        action(File.Exists(IndexPath) ? ReadIndex() : Initialize());
    }

    private List<FrpProfile> ReadIndex()
    {
        using var stream = new FileStream(IndexPath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        return JsonSerializer.Deserialize<List<FrpProfile>>(stream, Json) ?? throw new InvalidDataException(ServiceMessages.Get("FrpProfileStoreCouldNotReadTheFRPConfigurationList"));
    }

    private void Write(List<FrpProfile> profiles) =>
        ServerConfigFileIO.WriteAllTextAtomic(IndexPath, JsonSerializer.Serialize(profiles, Json));

    private List<FrpProfile> Initialize()
    {
        var prefs = loadLegacy();
        var result = new List<FrpProfile>();
        void Import(string directory, string filename, string command, string fallback, bool auto, bool hasConfig)
        {
            command = string.IsNullOrWhiteSpace(command) ? fallback : command.Trim();
            if (command == FrpIntegrationSettings.DefaultThirdPartyFrpcCommand) return;
            string defaultPath = directory == "." ? filename : Path.Combine(directory, filename);
            string relative = defaultPath;
            var executable = Regex.Match(command, """^(?:"(?<exe>[^"]+)"|(?<exe>\S+))\s*(?<args>.*)$""");
            if (!executable.Success) throw new InvalidDataException(ServiceMessages.Get("FrpProfileStoreTheLegacyFRPStartupCommandIsMissing"));
            string exe = executable.Groups["exe"].Value;
            if (directory != "." && !Path.IsPathRooted(exe)) exe = Path.Combine(directory, exe);
            if (command == fallback && !File.Exists(Resolve(exe)))
            {
                var path = Resolve(relative);
                if (!File.Exists(path) || directory != "." && !File.ReadLines(path).Any(line =>
                    line.Trim() is { Length: > 0 } value && value[0] is not ('#' or ';'))) return;
            }
            string args = executable.Groups["args"].Value;
            var flag = ConfigArgument.Match(args);
            if (flag.Success)
            {
                var path = flag.Groups["path"];
                relative = Path.IsPathRooted(path.Value) || directory == "." ? path.Value : Path.Combine(directory, path.Value);
                args = args.Remove(path.Index, path.Length).Insert(path.Index, "{config}");
                hasConfig = true;
            }
            // The old launcher created these defaults on first launch after importing the executable.
            if (hasConfig && relative == defaultPath && !File.Exists(Resolve(relative)) && File.Exists(Resolve(exe)))
                ServerConfigFileIO.WriteAllTextAtomic(Resolve(relative), filename == "frpc.toml"
                    ? "serverAddr = \"127.0.0.1\"\nserverPort = 7000\n" : "# frpc.ini\n");
            result.Add(new FrpProfile { Name = hasConfig ? Path.GetFileName(relative) : Path.GetFileNameWithoutExtension(exe),
                ConfigPath = hasConfig ? relative : "", ExecutablePath = exe, Arguments = args,
                WorkingDirectory = directory, AutoStart = auto });
        }
        var old = prefs.Frp;
        Import(".", "frpc.toml", old.FrpCommand, FrpIntegrationSettings.DefaultFrpCommand, prefs.AutoStartFrpOnLaunch, true);
        var hasIni = old.ThirdPartyFrpcLaunchMode == ThirdPartyFrpcLaunchMode.ConfigFile;
        var defaultCommand = hasIni ? FrpIntegrationSettings.DefaultThirdPartyFrpcConfigCommand : FrpIntegrationSettings.DefaultThirdPartyFrpcCommand;
        Import(Path.Combine("..", "third-party-frpc"), "frpc.ini", old.ThirdPartyFrpcCommand,
            defaultCommand, prefs.AutoStartThirdPartyFrpcOnLaunch, hasIni);
        Write(result);
        // Legacy commands were global. Consume them after the workspace index is durable.
        if (old != new FrpIntegrationSettings() || prefs.AutoStartFrpOnLaunch || prefs.AutoStartThirdPartyFrpcOnLaunch)
            migrated?.Invoke();
        return result;
    }
}
