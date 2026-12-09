using Avalonia.Controls;
using Avalonia.Layout;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Views;

internal static class AiBuildCreditsDrawer
{
    public static void Open(ILauncherGoExtensionUi ui, RobotService bot, AiBuildService credits)
    {
        var qq = Input("", _ => { });
        var code = Input("", _ => { });
        var amount = Integer(1, 1, 1000, _ => { });
        var status = new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        var rows = Fields((L("QQ 号", "QQ ID"), qq), (L("积分兑换码", "Credit redemption code"), code));
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var balance = new Button { Content = L("查询积分", "Check balance") };
        var redeem = new Button { Content = L("兑换积分", "Redeem credits") };
        var issue = new Button { Content = L("生成兑换码", "Create redemption code") };
        balance.Click += (_, _) => Run(() =>
        {
            var id = ParseId(qq.Text);
            status.Text = string.Format(L("QQ {0} 当前可用 {1} 积分。", "QQ {0} has {1} credits."), id, credits.Balance(id));
        });
        redeem.Click += (_, _) => Run(() =>
        {
            var id = ParseId(qq.Text);
            if (!credits.Redeem(id, code.Text ?? "")) throw new InvalidDataException(L("兑换码无效或已被使用。", "This code is invalid or has already been redeemed."));
            status.Text = string.Format(L("兑换成功。当前余额 {0} 积分。", "Credits redeemed. Balance is now {0}."), credits.Balance(id));
        });
        issue.Click += async (_, _) =>
        {
            try
            {
                var settings = await bot.LoadSettingsAsync();
                var admin = ParseId(qq.Text);
                bool authorized = settings.SuperUsers.Contains(admin) || settings.ProfileBindings.Any(binding => long.TryParse(binding.SuperUserId, out var id) && id == admin);
                if (!authorized) throw new InvalidDataException(L("只有 QQ Bot 设置中的超级管理员或实例管理员可以生成兑换码。", "Only a QQ Bot super user or linked instance admin may create codes."));
                int points = (int)(amount.Value ?? 1);
                code.Text = credits.IssueCode(admin, points);
                status.Text = string.Format(L("已生成 {0} 积分兑换码，请复制后发给使用者。", "Created a {0}-credit code. Copy and share it with its recipient."), points);
            }
            catch (Exception ex) { status.Text = ex.Message; }
        };
        actions.Children.Add(balance);
        actions.Children.Add(redeem);
        rows.Children.Add(actions);
        rows.Children.Add(new TextBlock { Text = L("QQ 号会在用户首次使用 /aibuild 时自动绑定账户并获得 3 个初始积分。每次成功生成消耗 1 积分，失败会退还。兑换码每码只能使用一次。", "A QQ account receives 3 initial credits on its first /aibuild request. Successful generations cost 1 credit and failed requests are refunded. Each code can be redeemed once."), TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        rows.Children.Add(Caption(L("生成兑换码所需积分", "Credits in the new code"), amount));
        rows.Children.Add(issue);
        rows.Children.Add(status);
        ui.OpenDrawer(L("AI建筑积分", "AI building credits"), rows);

        void Run(Action action)
        {
            try { action(); }
            catch (Exception ex) { status.Text = ex.Message; }
        }
    }

    private static long ParseId(string? value) =>
        long.TryParse(value?.Trim(), out var id) && id > 0
            ? id
            : throw new InvalidDataException(L("请输入有效的正整数 QQ 号。", "Enter a valid positive QQ ID."));
}
