namespace LauncherGo.Abstractions.Services;

public interface IGameRuntimePicker
{
    Task<string?> ChooseAsync(string serverExecutable, IReadOnlyList<string> versions, CancellationToken cancellationToken);
}
