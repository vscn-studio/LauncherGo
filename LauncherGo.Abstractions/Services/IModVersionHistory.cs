using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

public interface IModVersionHistory
{
    IReadOnlyList<ModVersionPeriod> List(InstanceProfile profile);
    // ID zero reads the current Mods directory. Positive IDs refer to immutable launch inventories.
    IReadOnlyList<ModVersionItem> Read(InstanceProfile profile, long id, CancellationToken token);
}
