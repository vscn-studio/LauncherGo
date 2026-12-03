using System.Text.Json;

namespace LauncherGo.PluginSdk;

/// <summary>Reads and atomically replaces settings.json in an extension's persistent data directory.</summary>
public sealed class ExtensionSettingsFile<T>(string dataDirectory, Func<T> createDefault) where T : class
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };
    private readonly string _path = Path.Combine(dataDirectory, "settings.json");

    public async Task<T> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_path)) return createDefault();
        using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        try { return await JsonSerializer.DeserializeAsync<T>(stream, Options, cancellationToken).ConfigureAwait(false) ?? createDefault(); }
        catch (JsonException) { return createDefault(); }
    }

    public async Task SaveAsync(T settings, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(dataDirectory);
        string temporary = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = File.Create(temporary))
                await JsonSerializer.SerializeAsync(stream, settings, Options, cancellationToken).ConfigureAwait(false);
            File.Move(temporary, _path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }
}
