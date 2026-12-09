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
            PlaceholderText = L("每行一个兑换码和积分，格式：兑换码 积分", "One code and credit amount per line, format: CODE CREDITS")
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
            var parsed = ParseCodes(codesInput.Text ?? "");
            credits.AddCodes(parsed);
            status.Text = string.Format(L("已添加 {0} 个积分兑换码。", "Added {0} credit codes."), parsed.Count);
            codesInput.Text = "";
            RenderCodes();
            return Task.CompletedTask;
        });

        var form = Fields((L("兑换码清单", "Redemption codes"), codesInput));
        form.Children.Add(new TextBlock
        {
            Text = L("每行填写一个兑换码和积分，例如：BUILD-2026-A 10。新用户不会自动获得积分。用户私聊机器人发送 /buildprint code <兑换码> 兑换。", "Enter one code and credit amount per line, for example BUILD-2026-A 10. New users receive no automatic credits. Users redeem by privately sending /buildprint code <code>."),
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

    private static List<(string Code, int Credits)> ParseCodes(string text)
    {
        var result = new List<(string Code, int Credits)>();
        foreach (var (line, index) in text.Split('\n').Select((line, index) => (line.Trim(), index + 1)))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (fields.Length != 2 || !int.TryParse(fields[1], out var amount) || amount is < 1 or > 1_000_000)
                throw new InvalidDataException(string.Format(L("第 {0} 行格式无效，请填写“兑换码 积分”。", "Line {0} is invalid. Enter CODE CREDITS."), index));
            if (result.Any(item => item.Code.Equals(fields[0], StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException(string.Format(L("第 {0} 行兑换码重复。", "Duplicate code on line {0}."), index));
            result.Add((fields[0], amount));
        }
        if (result.Count == 0) throw new InvalidDataException(L("请输入至少一个兑换码。", "Enter at least one redemption code."));
        return result;
    }
}
