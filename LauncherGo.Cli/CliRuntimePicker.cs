using LauncherGo.Abstractions.Services;

namespace LauncherGo.Cli;

internal sealed class CliRuntimePicker(string? defaultVersion) : IGameRuntimePicker
{
    internal delegate Task<string?> Prompt(string executable, IReadOnlyList<string> versions, CancellationToken token);
    private readonly AsyncLocal<(string? Version, Prompt? Ask)> _request = new();
    public void SetRequest(string? version, Prompt? ask) => _request.Value = (version, ask);

    public async Task<string?> ChooseAsync(string serverExecutable, IReadOnlyList<string> versions, CancellationToken token)
    {
        var (version, ask) = _request.Value;
        version ??= defaultVersion;
        if (version == null && ask != null) version = await ask(serverExecutable, versions, token);
        if (version != null && versions.Contains(version)) return version;
        throw new InvalidOperationException($"Choose an installed .NET runtime for {serverExecutable} with --runtime VERSION or LAUNCHERGO_GAME_RUNTIME. Installed: {string.Join(", ", versions)}");
    }

    public static async Task<string?> PromptAsync(string executable, IReadOnlyList<string> versions, CancellationToken token)
    {
        Console.Error.WriteLine($"Select the game runtime for {executable}:");
        for (int i = 0; i < versions.Count; i++) Console.Error.WriteLine($"  {i + 1}. {versions[i]}");
        Console.Error.Write("Version or number: ");
        var input = (await Console.In.ReadLineAsync(token))?.Trim();
        return int.TryParse(input, out int iSelected) && iSelected >= 1 && iSelected <= versions.Count
            ? versions[iSelected - 1] : input;
    }
}
