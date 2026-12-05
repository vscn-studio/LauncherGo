using System.Text.Json.Nodes;

namespace LauncherGo.Domains.Models;

public sealed record RemoteRevision<T>(string Revision, T Value);
public sealed record RemoteFrpProfile(FrpProfile Profile, FrpRuntimeStatus Status);
public sealed record RemoteFrpChange(FrpProfile Original, string Name, bool AutoStart, string? Program = null);
public sealed record RemoteEasyTierSettings(EasyTierIntegrationSettings Room, bool AutoStart);
public sealed record RemoteEasyTier(RemoteRevision<RemoteEasyTierSettings> Settings, EasyTierRuntimeStatus Status,
    bool CoreInstalled, bool CliInstalled);
public sealed record RemoteExtension(string Id, string Name, string Version, string Description, bool Enabled, bool Running, string? Error);
public sealed record RemoteCatalogExtension(string Id, string Name, string Version, string Description);
public sealed record RemoteExtensionCatalog(RemoteCatalogExtension[] Entries, bool IsPartial);
public sealed record RemoteExtensionLog(DateTimeOffset Timestamp, string Level, string Message);
public sealed record RemotePackage(string FileName, string Version, string Size);
public sealed record RemoteBuild(ServerEngine Engine, string Version, string Build);
public sealed record RemoteInstanceSettings(string Name, RemoteBuild Build, bool HideBanner);
public sealed record RemoteEngineOptions(RemoteRevision<RemoteInstanceSettings> Settings, RemoteBuild[] Builds, bool Running);
public sealed record RemoteGameRule(string Key, string LabelZh, string LabelEn, string Category, string Value,
    string Type, IReadOnlyList<string> Choices, bool CreationOnly);
public sealed record RemoteGameSettings(JsonObject Server, JsonObject World, RemoteGameRule[] Rules, string[] PlayStyles, bool Generated);
public sealed record RemoteGameChanges(string Revision, JsonObject Server, JsonObject World, Dictionary<string, string> Rules);
public sealed record RemoteSave(string FileName, long Size, DateTimeOffset Modified, bool Active, bool Exists);
public sealed record RemoteSaveList(RemoteSave[] Saves, RemoteSave[] Backups);
public sealed record RemoteModAction(string Action, string ModId, string Version, string? TargetVersion = null, string? ReleaseFile = null);
