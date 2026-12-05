using LauncherGo.Domains.Models;
using LauncherGo.QQBot.Services;
using LauncherGo.QQBot.Configuration;
using Xunit;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.Tests;

public sealed class RobotCommandScopeTests
{
    private static readonly InstanceProfile ProfileA = new()
    {
        Id = "profile-a",
        Name = "Server A"
    };

    private static readonly InstanceProfile ProfileB = new()
    {
        Id = "profile-b",
        Name = "Server B"
    };

    [Fact]
    public void PrivateCommand_UsesProfileBoundToSuperUser()
    {
        var scope = CreateScope(
            bindings:
            [
                Binding(ProfileA.Id, groupId: 10001, superUserId: 42)
            ]);

        var result = Resolve(scope, userId: 42, groupId: null, selector: string.Empty);

        Assert.Same(ProfileA, result.Profile);
        Assert.Empty(result.ErrorMessage);
    }

    [Fact]
    public void BoundSuperUser_CannotControlAnotherProfileExplicitly()
    {
        var scope = CreateScope(
            bindings:
            [
                Binding(ProfileA.Id, groupId: 10001, superUserId: 42)
            ]);

        var result = Resolve(scope, userId: 42, groupId: null, selector: ProfileB.Name);

        Assert.Null(result.Profile);
        Assert.Contains(L("无权控制", "lack permission to manage"), result.ErrorMessage);
    }

    [Fact]
    public void MultipleFallbackProfiles_RequireExplicitTarget()
    {
        var scope = CreateScope(superUsers: [42]);

        var result = Resolve(scope, userId: 42, groupId: null, selector: string.Empty);

        Assert.Null(result.Profile);
        Assert.Contains(L("明确选择", "Specify the instance"), result.ErrorMessage);
    }

    [Fact]
    public void MultipleGroupProfiles_RequireExplicitTargetForGlobalAdmin()
    {
        var scope = CreateScope(
            superUsers: [42],
            bindings:
            [
                Binding(ProfileA.Id, groupId: 10001),
                Binding(ProfileB.Id, groupId: 10001)
            ]);

        var ambiguous = Resolve(scope, userId: 42, groupId: 10001, selector: string.Empty);
        var explicitTarget = Resolve(scope, userId: 42, groupId: 10001, selector: ProfileB.Name);

        Assert.Null(ambiguous.Profile);
        Assert.Contains(L("明确选择", "Specify the instance"), ambiguous.ErrorMessage);
        Assert.Same(ProfileB, explicitTarget.Profile);
    }

    [Fact]
    public void AdminCommand_FromUnboundGroup_IsRejected()
    {
        var scope = CreateScope(superUsers: [42], boundGroupIds: [10001]);

        var result = Resolve(scope, userId: 42, groupId: 20002, selector: ProfileA.Name);

        Assert.Null(result.Profile);
        Assert.Contains(L("当前群未绑定", "This group is not linked"), result.ErrorMessage);
    }

    [Fact]
    public void InvalidBinding_DoesNotPromoteSuperUserToGlobalAdmin()
    {
        var scope = CreateScope(
            superUsers: [42],
            bindings:
            [
                Binding(string.Empty, superUserId: 42)
            ]);

        Assert.False(scope.IsAdmin(42));
    }

    [Fact]
    public void McpWorkspaceAccessRequiresGlobalAdminGroupAndBotScope()
    {
        var scope = CreateScope(superUsers: [42], boundGroupIds: [100],
            bindings: [Binding(ProfileA.Id, groupId: 200, superUserId: 43)]);
        InstanceProfile[] profiles = [ProfileA, ProfileB];
        Assert.Null(scope.GetMcpProfiles(42, 0, profiles, _ => true));
        Assert.Null(scope.GetMcpProfiles(42, 100, profiles, _ => true));
        Assert.Same(ProfileA, Assert.Single(scope.GetMcpProfiles(42, 200, profiles, _ => true)!));
        Assert.Same(ProfileA, Assert.Single(scope.GetMcpProfiles(43, 0, profiles, _ => true)!));
        Assert.Same(ProfileA, Assert.Single(scope.GetMcpProfiles(43, 0, [ProfileA], _ => true)!));
        Assert.Same(ProfileB, Assert.Single(scope.GetMcpProfiles(42, 100, profiles, id => id == ProfileB.Id)!));
        Assert.Empty(scope.GetMcpProfiles(42, 300, profiles, _ => true)!);
        Assert.Empty(scope.GetMcpProfiles(44, 100, profiles, _ => true)!);
    }

    private static RobotCommandScope CreateScope(
        IReadOnlyList<long>? superUsers = null,
        IReadOnlyList<long>? boundGroupIds = null,
        IReadOnlyList<RobotProfileBinding>? bindings = null)
    {
        return new RobotCommandScope(superUsers, boundGroupIds, bindings);
    }

    private static RobotServerCommandTargetResolution Resolve(
        RobotCommandScope scope,
        long userId,
        long? groupId,
        string selector)
    {
        return RobotServerCommandTargetResolver.Resolve(
            [ProfileA, ProfileB],
            [ProfileA.Id, ProfileB.Id],
            scope,
            userId,
            groupId,
            selector);
    }

    private static RobotProfileBinding Binding(
        string profileId,
        long groupId = 0,
        long superUserId = 0)
    {
        return new RobotProfileBinding
        {
            ProfileId = profileId,
            GroupId = groupId > 0 ? groupId.ToString() : string.Empty,
            SuperUserId = superUserId > 0 ? superUserId.ToString() : string.Empty
        };
    }
}
