using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

public interface IInstanceProfileService
{
    IReadOnlyList<string> GetInstalledVersions();

    IReadOnlyList<InstanceProfile> GetProfiles();

    InstanceProfile? GetProfileById(string profileId);

    InstanceProfile CreateProfile(string profileName, string version);

    InstanceProfile CreateProfile(string profileName, string version, string directoryPath) =>
        CreateProfile(profileName, version);

    InstanceProfile CreateProfile(string name, string version, string directory, ServerEngine engine, string build) =>
        engine == ServerEngine.Vanilla ? CreateProfile(name, version, directory) : throw new NotSupportedException();

    Task<InstanceProfile> CreateProfileAsync(string name, string version, string directory, ServerEngine engine, string build,
        CancellationToken token = default) => Task.Run(() => CreateProfile(name, version, directory, engine, build), token);

    InstanceProfile ImportProfile(string directoryPath);

    InstanceProfile ImportProfile(string directoryPath, ServerEngine engine, string version, string build) =>
        engine == ServerEngine.Vanilla ? ImportProfile(directoryPath) : throw new NotSupportedException();

    void UpdateProfile(InstanceProfile profile);

    int DeleteProfiles(IReadOnlyCollection<string> profileIds, bool deleteData);

    string GetDefaultSaveFilePath(string profileId);

    string EnsureVersionInstalled(string version);
}
