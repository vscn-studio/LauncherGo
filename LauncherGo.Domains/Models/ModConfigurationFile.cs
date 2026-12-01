namespace LauncherGo.Domains.Models;

public sealed record ModConfigurationFile(string FullPath, string RelativePath, DateTimeOffset Created, DateTimeOffset Modified,
    ModEntry? Owner, string? TemplatePath)
{
    public string Name => Path.GetFileName(FullPath);
    public string Directory => Path.GetDirectoryName(FullPath)!;
    public ModIconSource? Icon => Owner?.IconAssetPath is { } icon ? new(Owner.FilePath, icon) : null;
}
