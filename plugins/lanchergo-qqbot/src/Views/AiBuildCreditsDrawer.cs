using System.Globalization;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Views;

internal static class AiBuildCreditsDrawer
{
    public static void Open(ILauncherGoExtensionUi ui, AiBuildService credits)
    {
        var codesInput = new TextBox
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 100,
            PlaceholderText = L("每行一个兑换码，行末填写积分数", "One code per line, with credits at the end")
        };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var accountsTable = new ContentControl();
        var codesTable = new ContentControl();

        var refresh = ui.IconButton("RefreshCw", L("刷新表格", "Refresh tables"), () =>
        {
            RenderTables();
            return Task.CompletedTask;
        });
        var addCodes = ui.IconButton("Import", L("导入兑换码", "Import codes"), () =>
        {
            var parsed = AiBuildCredits.ParseCodes(codesInput.Text ?? "");
            credits.AddCodes(parsed);
            status.Text = string.Format(L("已添加 {0} 个积分兑换码。", "Added {0} credit codes."), parsed.Count);
            codesInput.Text = "";
            RenderCodes();
            return Task.CompletedTask;
        });

        var form = Fields((L("兑换码清单", "Redemption codes"), codesInput));
        form.Children.Add(new TextBlock
        {
            Text = L("兑换码可使用自定义文字和符号，但不能包含空格。每行末尾填写积分数，例如：活动兑换-2026! 10。新用户不会自动获得积分。用户私聊机器人发送 /buildprint code <兑换码> 兑换。", "Use custom codes with text and symbols, without spaces. Put the credit amount at the end of each line, for example Event-Reward-2026! 10. New users receive no automatic credits. Users redeem by privately sending /buildprint code <code>."),
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.8
        });
        form.Children.Add(Actions(addCodes));
        form.Children.Add(status);
        form.Children.Add(Heading(L("用户积分", "User credits"), refresh));
        form.Children.Add(accountsTable);
        form.Children.Add(Heading(L("兑换码记录", "Redemption code records")));
        form.Children.Add(codesTable);

        RenderTables();
        ui.OpenDrawer(L("AI建筑积分", "AI building credits"), form);

        void RenderTables()
        {
            accountsTable.Content = ui.Table(
            [
                (L("QQ 号", "QQ ID"), 140),
                (L("当前积分", "Balance"), 90),
                (L("新余额", "New balance"), 110),
                (L("操作", "Action"), 58)
            ], credits.Accounts().Select(account =>
            {
                var current = new TextBlock { Text = account.Balance.ToString(CultureInfo.InvariantCulture), VerticalAlignment = VerticalAlignment.Center };
                var balance = Input(current.Text, _ => { });
                balance.Classes.Add("tableEditor");
                var save = ui.IconButton("Save", L("保存余额", "Save balance"), () =>
                {
                    if (!int.TryParse(balance.Text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var value) ||
                        value > 1_000_000)
                    {
                        status.Text = L("余额须为 0 至 1,000,000 的整数。", "Enter a whole number from 0 to 1,000,000.");
                        return Task.CompletedTask;
                    }
                    credits.SetBalance(account.Qq, value);
                    balance.Text = current.Text = value.ToString(CultureInfo.InvariantCulture);
                    status.Text = string.Format(L("已保存 QQ {0} 的余额。", "Saved the balance for QQ {0}."), account.Qq);
                    return Task.CompletedTask;
                });
                return (object?[])[account.Qq.ToString(), current, balance, save];
            }), 0, L("暂无用户积分记录", "No user credit records"));
            RenderCodes();
        }

        void RenderCodes()
        {
            codesTable.Content = ui.Table(
            [
                (L("兑换码", "Code"), 170),
                (L("积分", "Credits"), 65),
                (L("使用者 QQ", "Redeemed by QQ"), 110),
                (L("兑换时间", "Redeemed at"), 175)
            ], credits.Codes().Select(code => (object?[])[
                code.Code,
                code.Credits,
                code.RedeemedBy?.ToString() ?? L("未使用", "Unused"),
                code.RedeemedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "—"
            ]), 0, L("暂无兑换码记录", "No redemption code records"));
        }

    }

}
