using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.PluginSdk.Hosting;

public sealed record LauncherRestartState
{
    public Guid[] Frp { get; init; } = [];
    public bool EasyTier { get; init; }
    public bool Mcp { get; init; }
    public Dictionary<string, string[]> Extensions { get; init; } = new();

    public static LauncherRestartState Capture(IFrpService frp, IEnumerable<Guid> owned, bool easyTier, bool mcp) =>
        new() { Frp = owned.Where(id => frp.GetCurrentStatus(id).IsRunning).ToArray(), EasyTier = easyTier, Mcp = mcp };

    public static IEnumerable<FrpProfile> ProfilesToStart(IReadOnlyList<FrpProfile> profiles, LauncherRestartState? restart) =>
        profiles.Where(p => restart?.Frp.Contains(p.Id) ?? p.AutoStart);

    private static string FilePath(string workspace) => Path.Combine(workspace, ".runtime", "launcher-restart.json");

    public Task SaveAsync(string workspace)
    {
        var path = FilePath(workspace);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return BackgroundHostFiles.WriteAsync(path, this);
    }

    public static Task UpdatePendingAsync(string workspace, Func<LauncherRestartState, LauncherRestartState> update)
    {
        var pending = BackgroundHostFiles.Read<LauncherRestartState>(FilePath(workspace));
        return pending is { Frp: not null, Extensions: not null } ? update(pending).SaveAsync(workspace) : Task.CompletedTask;
    }

    public static LauncherRestartState? Take(string workspace)
    {
        var path = FilePath(workspace);
        if (!File.Exists(path)) return null;
        var claimed = path + "." + Guid.NewGuid().ToString("N");
        try { File.Move(path, claimed); }
        catch (FileNotFoundException) { return null; }
        try
        {
            var state = JsonSerializer.Deserialize<LauncherRestartState>(File.ReadAllText(claimed), BackgroundHostFiles.JsonOptions);
            return state is { Frp: not null, Extensions: not null } ? state : throw new InvalidDataException("Invalid launcher restart state.");
        }
        finally { File.Delete(claimed); }
    }
}
