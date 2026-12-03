using Avalonia.Controls;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerBridge.Views;

internal static class ServerBridgeSettingsDrawer
{
    public static async Task OpenAsync(InstanceProfile profile, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui, Func<Task> refresh)
    {
        var config = await api.ServerBridge.LoadSettingsAsync(profile);
        var draft = config;
        var token = new TextBox { Text = config.AccessToken, IsReadOnly = true, PasswordChar = '●' };
        var show = Check("显示令牌", false, v => token.PasswordChar = v ? '\0' : '●');
        var general = Fields(("本机端口", Integer(config.Port, 1024, 65535, v => draft = draft with { Port = v })),
            ("查询超时（毫秒）", Integer(config.QueryTimeoutMilliseconds, 500, 30000, v => draft = draft with { QueryTimeoutMilliseconds = v })),
            ("最大指令长度", Integer(config.MaxCommandLength, 256, 16384, v => draft = draft with { MaxCommandLength = v })),
            ("访问令牌", token));
        general.Children.Insert(0, Check("启用 ServerBridge", draft.Enabled, v => draft = draft with { Enabled = v }));
        general.Children.Add(show);
        general.Children.Add(Check("允许旧版转发回退", draft.AllowRelayFallback, v => draft = draft with { AllowRelayFallback = v }));
        var fields = new StackPanel { Spacing = 6, Children = {
            Check("玩家扩展信息", draft.IncludeExtendedPlayerInfo, v => draft = draft with { IncludeExtendedPlayerInfo = v }),
            Check("世界详情", draft.IncludeWorldDetails, v => draft = draft with { IncludeWorldDetails = v }),
            Check("性能信息", draft.IncludePerformanceInfo, v => draft = draft with { IncludePerformanceInfo = v }),
            Check("敏感字段", draft.IncludeSensitiveFields, v => draft = draft with { IncludeSensitiveFields = v })
        } };
        string[] known = ["player.joined","player.left","player.died","chat","server.notification"];
        var selected = config.EventTypes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var events = new StackPanel { Spacing = 6 };
        foreach (var evt in known)
            events.Children.Add(Check(evt, selected.Contains(evt), v => { if (v) selected.Add(evt); else selected.Remove(evt); }));
        var extra = new TextBox { Text = string.Join(", ", selected.Except(known, StringComparer.OrdinalIgnoreCase)) };
        events.Children.Add(Caption("其他事件类型",extra));
        ui.OpenForm("ServerBridge · " + profile.Name, IconTabs(("连接", "Plug", general), ("数据字段", "Database", fields),
            ("订阅事件", "Radio", events)), async () =>
        {
            var current = await api.ServerBridge.LoadSettingsAsync(profile);
            var custom = (extra.Text ?? "").Split([',','，',';','\n'],StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            await api.ServerBridge.SaveSettingsAsync(profile, draft with { AccessToken = current.AccessToken,
                EventTypes = selected.Intersect(known, StringComparer.OrdinalIgnoreCase).Concat(custom).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() });
            api.Log("已保存桥接设置 · " + profile.Name);
            await refresh();
        });
    }
}
