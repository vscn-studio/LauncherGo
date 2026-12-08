using System.Globalization;
using LauncherGo.Domains.Models;

using LauncherGo.QQBot.Configuration;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Services;

internal sealed class RobotCommandScope
{
    private readonly HashSet<long> _superUsers;
    private readonly HashSet<long> _boundGroupIds;
    private readonly IReadOnlyDictionary<long, HashSet<string>> _profilesByGroupId;
    private readonly IReadOnlyDictionary<long, HashSet<string>> _profilesBySuperUserId;

    public RobotCommandScope(
        IEnumerable<long>? superUsers,
        IEnumerable<long>? boundGroupIds,
        IEnumerable<RobotProfileBinding>? bindings)
    {
        _superUsers = (superUsers ?? [])
            .Where(static id => id > 0)
            .ToHashSet();
        _boundGroupIds = (boundGroupIds ?? [])
            .Where(static id => id > 0)
            .ToHashSet();

        var profilesByGroupId = new Dictionary<long, HashSet<string>>();
        var profilesBySuperUserId = new Dictionary<long, HashSet<string>>();
        var bindingSuperUserIds = new HashSet<long>();
        foreach (var binding in bindings ?? [])
        {
            var profileId = binding.ProfileId?.Trim() ?? string.Empty;
            var superUserId = ParsePositiveInt64(binding.SuperUserId);
            if (superUserId > 0)
            {
                bindingSuperUserIds.Add(superUserId);
            }

            if (string.IsNullOrWhiteSpace(profileId))
            {
                continue;
            }

            var groupId = ParsePositiveInt64(binding.GroupId);
            if (groupId > 0)
            {
                AddProfile(profilesByGroupId, groupId, profileId);
                _boundGroupIds.Add(groupId);
            }

            if (superUserId > 0)
            {
                AddProfile(profilesBySuperUserId, superUserId, profileId);
            }
        }

        _superUsers.ExceptWith(bindingSuperUserIds);
        _profilesByGroupId = profilesByGroupId;
        _profilesBySuperUserId = profilesBySuperUserId;
    }

    public bool IsAdmin(long userId)
    {
        return userId > 0 &&
               (_superUsers.Contains(userId) || _profilesBySuperUserId.ContainsKey(userId));
    }

    public bool IsGroupBound(long groupId)
    {
        return groupId > 0 && _boundGroupIds.Contains(groupId);
    }

    public bool CanPublishToGroup(long userId, long groupId)
    {
        if (!IsAdmin(userId) || !IsGroupBound(groupId)) return false;
        var profileIds = GetProfileIdsForGroup(groupId);
        return profileIds.Count == 0
            ? _superUsers.Contains(userId)
            : profileIds.Any(profileId => CanControlProfile(userId, profileId));
    }

    // Null represents workspace access, including tools which cannot target just one instance.
    public InstanceProfile[]? GetMcpProfiles(long userId, long groupId, IReadOnlyList<InstanceProfile> profiles, Func<string, bool> acceptsProfile)
    {
        if (!IsAdmin(userId) || groupId > 0 && !IsGroupBound(groupId)) return [];
        var allowed = profiles.Where(p => acceptsProfile(p.Id) &&
            RobotServerCommandTargetResolver.IsAuthorized(this, userId, groupId, p.Id)).ToArray();
        return _superUsers.Contains(userId) && !_profilesByGroupId.ContainsKey(groupId) && allowed.Length == profiles.Count
            ? null : allowed;
    }

    public bool CanControlProfile(long userId, string profileId)
    {
        if (userId <= 0 || string.IsNullOrWhiteSpace(profileId))
        {
            return false;
        }

        if (_profilesBySuperUserId.TryGetValue(userId, out var scopedProfiles) && scopedProfiles.Count > 0)
        {
            return scopedProfiles.Contains(profileId.Trim());
        }

        return _superUsers.Contains(userId);
    }

    public IReadOnlyList<string> GetProfileIdsForGroup(long groupId)
    {
        return GetProfileIds(_profilesByGroupId, groupId);
    }

    public IReadOnlyList<string> GetProfileIdsForSuperUser(long userId)
    {
        return GetProfileIds(_profilesBySuperUserId, userId);
    }

    private static void AddProfile(
        IDictionary<long, HashSet<string>> profilesById,
        long id,
        string profileId)
    {
        if (!profilesById.TryGetValue(id, out var profiles))
        {
            profiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            profilesById[id] = profiles;
        }

        profiles.Add(profileId);
    }

    private static IReadOnlyList<string> GetProfileIds(
        IReadOnlyDictionary<long, HashSet<string>> profilesById,
        long id)
    {
        return profilesById.TryGetValue(id, out var profiles)
            ? profiles.OrderBy(static profileId => profileId, StringComparer.OrdinalIgnoreCase).ToList()
            : [];
    }

    private static long ParsePositiveInt64(string? value)
    {
        return long.TryParse(value?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id
            : 0;
    }
}

internal static class RobotServerCommandTargetResolver
{
    public static RobotServerCommandTargetResolution Resolve(
        IReadOnlyList<InstanceProfile> profiles,
        IReadOnlyCollection<string> fallbackProfileIds,
        RobotCommandScope commandScope,
        long userId,
        long? groupId,
        string? targetSelector)
    {
        if (!commandScope.IsAdmin(userId))
        {
            return Failed("Permission denied. Super admin only.");
        }

        if (groupId is > 0 && !commandScope.IsGroupBound(groupId.Value))
        {
            return Failed(L("当前群未绑定机器人，不能执行服务器管理指令。", "This group is not linked to the bot. Server administration commands are unavailable."));
        }

        var selector = targetSelector?.Trim() ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(selector))
        {
            var explicitTarget = ResolveExplicitProfile(profiles, selector);
            if (!string.IsNullOrWhiteSpace(explicitTarget.ErrorMessage) || explicitTarget.Profile is null)
            {
                return explicitTarget;
            }

            return ValidateAuthorization(commandScope, userId, groupId, explicitTarget.Profile);
        }

        var contextProfileIds = groupId is > 0
            ? commandScope.GetProfileIdsForGroup(groupId.Value)
            : commandScope.GetProfileIdsForSuperUser(userId);
        var candidateIds = contextProfileIds.Count > 0
            ? contextProfileIds
            : fallbackProfileIds
                .Where(static id => !string.IsNullOrWhiteSpace(id))
                .Select(static id => id.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

        var candidates = candidateIds
            .Select(profileId => profiles.FirstOrDefault(profile =>
                profile.Id.Equals(profileId, StringComparison.OrdinalIgnoreCase)))
            .OfType<InstanceProfile>()
            .Where(profile => IsAuthorized(commandScope, userId, groupId, profile.Id))
            .DistinctBy(static profile => profile.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (candidates.Count == 1)
        {
            return Succeeded(candidates[0]);
        }

        if (candidates.Count > 1)
        {
            return Failed(
                string.Format(L("请用名称或 ID 明确选择要管理的实例：{0}", "Specify the instance by name or ID: {0}"), FormatProfiles(candidates)));
        }

        if (contextProfileIds.Count > 0)
        {
            return Failed(L("找不到绑定的实例或没有管理权限，请检查机器人绑定。", "The linked instance is missing or you lack permission to manage it. Check the bot's instance link."));
        }

        return Failed(L("请使用名称或 ID 明确选择要管理的实例。", "Specify the instance by name or ID."));
    }

    private static RobotServerCommandTargetResolution ResolveExplicitProfile(
        IReadOnlyList<InstanceProfile> profiles,
        string selector)
    {
        var idMatch = profiles.FirstOrDefault(profile =>
            profile.Id.Equals(selector, StringComparison.OrdinalIgnoreCase));
        if (idMatch is not null)
        {
            return Succeeded(idMatch);
        }

        var nameMatches = profiles
            .Where(profile => profile.Name.Equals(selector, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return nameMatches.Count switch
        {
            1 => Succeeded(nameMatches[0]),
            > 1 => Failed(string.Format(L("存在多个同名实例，请使用 ID 明确选择：{0}", "Multiple instances have this name. Specify the instance by ID: {0}"), FormatProfiles(nameMatches))),
            _ => Failed(string.Format(L("未找到实例：{0}", "Instance not found: {0}"), selector))
        };
    }

    private static RobotServerCommandTargetResolution ValidateAuthorization(
        RobotCommandScope commandScope,
        long userId,
        long? groupId,
        InstanceProfile profile)
    {
        return IsAuthorized(commandScope, userId, groupId, profile.Id)
            ? Succeeded(profile)
            : Failed(string.Format(L("无权控制实例：{0}", "You lack permission to manage {0}."), profile.Name));
    }

    internal static bool IsAuthorized(
        RobotCommandScope commandScope,
        long userId,
        long? groupId,
        string profileId)
    {
        if (!commandScope.CanControlProfile(userId, profileId))
        {
            return false;
        }

        if (groupId is not > 0)
        {
            return true;
        }

        var groupProfileIds = commandScope.GetProfileIdsForGroup(groupId.Value);
        return groupProfileIds.Count == 0 ||
               groupProfileIds.Contains(profileId, StringComparer.OrdinalIgnoreCase);
    }

    private static string FormatProfiles(IEnumerable<InstanceProfile> profiles)
    {
        return string.Join("、", profiles.Select(profile => $"{profile.Name} ({profile.Id})"));
    }

    private static RobotServerCommandTargetResolution Succeeded(InstanceProfile profile)
    {
        return new RobotServerCommandTargetResolution(profile, string.Empty);
    }

    private static RobotServerCommandTargetResolution Failed(string message)
    {
        return new RobotServerCommandTargetResolution(null, message);
    }
}

internal readonly record struct RobotServerCommandTargetResolution(
    InstanceProfile? Profile,
    string ErrorMessage);
