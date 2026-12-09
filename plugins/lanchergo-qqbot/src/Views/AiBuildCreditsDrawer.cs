using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Views;

internal static class AiBuildCreditsDrawer
{
    public static void Open(ILauncherGoExtensionUi ui, RobotService bot, AiBuildService credits)
    {
        var adminQq = Input("", _ => { });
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

        var refresh = new Button { Content = L("刷新表格", "Refresh tables") };
        refresh.Click += (_, _) => RenderTables();
        var addCodes = new Button { Content = L("添加兑换码", "Add redemption codes") };
        addCodes.Click += async (_, _) =>
        {
            try
            {
                var admin = ParseId(adminQq.Text);
                var settings = await bot.LoadSettingsAsync();
                bool authorized = settings.SuperUsers.Contains(admin) || settings.ProfileBindings.Any(binding => long.TryParse(binding.SuperUserId, out var id) && id == admin);
                if (!authorized) throw new InvalidDataException(L("只有 QQ Bot 设置中的超级管理员或实例管理员可以添加兑换码。", "Only a QQ Bot super user or linked instance admin may add codes."));

                var parsed = ParseCodes(codesInput.Text ?? "");
                credits.AddCodes(parsed, admin);
                status.Text = string.Format(L("已添加 {0} 个积分兑换码。", "Added {0} credit codes."), parsed.Count);
                codesInput.Text = "";
                RenderTables();
            }
            catch (Exception ex) { status.Text = ex.Message; }
        };

        var form = new StackPanel { Spacing = 8 };
        form.Children.Add(Caption(L("管理员 QQ 号", "Administrator QQ ID"), adminQq));
        form.Children.Add(Caption(L("兑换码清单", "Redemption codes"), codesInput));
        form.Children.Add(new TextBlock
        {
            Text = L("每行填写一个兑换码和积分，例如：BUILD-2026-A 10。新用户不会自动获得积分。用户私聊机器人发送 /buildprint code <兑换码> 兑换。", "Enter one code and credit amount per line, for example BUILD-2026-A 10. New users receive no automatic credits. Users redeem by privately sending /buildprint code <code>."),
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.8
        });
        form.Children.Add(Actions(addCodes, refresh));
        form.Children.Add(status);
        form.Children.Add(Heading(L("用户积分", "User credits")));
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
                (L("积分", "Credits"), 105),
                (L("调整", "Adjustment"), 210),
                (L("操作", "Action"), 74)
            ], credits.Accounts().Select(account =>
            {
                var balance = Integer(account.Balance, 0, 1_000_000, _ => { });
                var adjustment = Integer(1, 1, 1_000_000, _ => { });
                var minus = new Button { Content = "−" };
                var plus = new Button { Content = "+" };
                minus.Click += (_, _) => ApplyAdjustment(account.Qq, -(int)(adjustment.Value ?? 1));
                plus.Click += (_, _) => ApplyAdjustment(account.Qq, (int)(adjustment.Value ?? 1));
                var adjustButtons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { adjustment, minus, plus } };
                var save = new Button { Content = L("保存", "Save") };
                save.Click += (_, _) => Run(() => credits.SetBalance(account.Qq, (int)(balance.Value ?? 0)));
                return (object?[])[account.Qq.ToString(), balance, adjustButtons, save];
            }), 0, L("暂无用户积分记录", "No user credit records"));

            codesTable.Content = ui.Table(
            [
                (L("兑换码", "Code"), 170),
                (L("积分", "Credits"), 65),
                (L("创建者 QQ", "Created by QQ"), 110),
                (L("使用者 QQ", "Redeemed by QQ"), 110),
                (L("兑换时间", "Redeemed at"), 175)
            ], credits.Codes().Select(code => (object?[])[
                code.Code,
                code.Credits,
                code.CreatedBy.ToString(),
                code.RedeemedBy?.ToString() ?? L("未使用", "Unused"),
                code.RedeemedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "—"
            ]), 0, L("暂无兑换码记录", "No redemption code records"));
        }

        void ApplyAdjustment(long qq, int delta)
        {
            Run(() => credits.AdjustBalance(qq, delta));
        }

        void Run(Action action)
        {
            try { action(); status.Text = L("积分已更新。", "Credits updated."); RenderTables(); }
            catch (Exception ex) { status.Text = ex.Message; }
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

    private static long ParseId(string? value) =>
        long.TryParse(value?.Trim(), out var id) && id > 0
            ? id
            : throw new InvalidDataException(L("请输入有效的正整数 QQ 号。", "Enter a valid positive QQ ID."));
}
