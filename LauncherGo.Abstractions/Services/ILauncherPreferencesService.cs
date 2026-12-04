using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

public interface ILauncherPreferencesService
{
    LauncherPreferences Load();

    LauncherPreferences LoadForStartup() => Load();

    void Save(LauncherPreferences preferences);
}
