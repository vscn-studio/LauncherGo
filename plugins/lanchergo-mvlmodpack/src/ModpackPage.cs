using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.MvlModpack;

internal static class ModpackPage
{
    public static Control Build(ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui, MvlModpackExtension extension)
    {
        var table = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var notice = new TextBlock { IsVisible = false, TextWrapping = TextWrapping.Wrap };
        void Report(string message)
        {
            notice.Text = message;
            notice.IsVisible = true;
        }

        async Task CopyAsync(string url)
        {
            if (TopLevel.GetTopLevel(table)?.Clipboard is not { } clipboard)
                throw new InvalidOperationException(L("无法访问剪贴板。", "Clipboard unavailable."));
            await clipboard.SetTextAsync(url);
            Report(L("已复制链接", "Link copied"));
        }

        async Task ApplyAsync(ModpackPublisher publisher, ModpackSettings settings)
        {
            await publisher.ConfigureAsync(settings);
            if (publisher.IsRunning) await Task.Run(() => publisher.ReadAsync(default));
            Render();
        }

        object?[] Row(InstanceProfile profile)
        {
            var publisher = extension.ForProfile(profile.Id);
            var settings = publisher.Settings;
            var toggle = Switch(L("发布整合包 · ", "Publish modpack · ") + profile.Name, settings.Enabled,
                enabled => ApplyAsync(publisher, publisher.Settings with { Enabled = enabled }), ex => Report(ex.Message));
            var edit = ui.IconButton("Settings", L("整合包设置", "Modpack settings"), () =>
            {
                OpenSettings(ui, profile, publisher, ApplyAsync);
                return Task.CompletedTask;
            });
            var copy = ui.IconButton("Copy", L("复制清单链接", "Copy manifest URL"), () => CopyAsync(settings.ManifestUrl));
            var import = ui.IconButton("Link", L("复制 MVL 导入链接", "Copy MVL import link"), () => CopyAsync(settings.ImportUrl));
            copy.IsEnabled = import.IsEnabled = publisher.IsRunning && publisher.Error == null;
            var link = new SelectableTextBlock
            {
                Text = publisher.IsRunning ? settings.ManifestUrl : settings.Port.ToString(),
                TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center
            };
            var status = new TextBlock
            {
                Text = publisher.Error ?? (publisher.IsRunning ? publisher.Version : L("已关闭", "Off")),
                TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center
            };
            return [profile.Name, toggle, link, status, publisher.IsRunning ? publisher.ModCount : "—", Actions(edit, copy, import)];
        }

        void Render()
        {
            notice.IsVisible = false;
            table.Content = ui.Table([(L("实例", "Instance"), 120), (L("启用", "Enabled"), 80),
                    (L("清单链接 / 端口", "Manifest URL / Port"), 190), (L("版本 / 状态", "Version / Status"), 152),
                    (L("模组", "Mods"), 60), (L("操作", "Actions"), 118)],
                api.Instances.GetProfiles().Select(Row), 2, L("暂无实例", "No instances"));
        }

        async Task RefreshAsync()
        {
            foreach (var profile in api.Instances.GetProfiles())
            {
                var publisher = extension.ForProfile(profile.Id);
                if (publisher.IsRunning) await Task.Run(() => publisher.ReadAsync(default, force: true));
            }
            Render();
        }

        ui.AddPageAction("RefreshCw", L("刷新整合包", "Refresh modpacks"), RefreshAsync);
        table.AttachedToVisualTree += async (_, _) =>
        {
            try { await RefreshAsync(); }
            catch (Exception ex) { Report(ex.Message); }
        };
        return IconTabs((L("实例", "Instances"), "Server", Page(table, notice)), (L("日志", "Logs"), "ScrollText", ui.LogView()));
    }

    private static void OpenSettings(ILauncherGoExtensionUi ui, InstanceProfile profile, ModpackPublisher publisher,
        Func<ModpackPublisher, ModpackSettings, Task> apply)
    {
        var draft = publisher.Settings;
        var port = Integer(Math.Clamp(draft.Port, 1, 65535), 1, 65535, value => draft = draft with { Port = value });
        var host = Input(draft.Host, value => draft = draft with { Host = value.Trim() });
        var publishing = Fields((L("监听端口", "Listen port"), port), (L("分享链接的域名或 IP", "Domain or IP for sharing"), host));
        publishing.Children.Add(new TextBlock
        {
            Text = L("服务监听所有网络接口。127.0.0.1 仅供本机导入，分享给玩家时请填写他们能访问的地址。",
                "The service listens on all interfaces. Use 127.0.0.1 for local imports or a host players can reach for sharing."),
            TextWrapping = TextWrapping.Wrap
        });

        var id = new TextBox { Text = draft.ModpackId, PlaceholderText = publisher.DefaultModpackId };
        var name = new TextBox { Text = draft.ModpackName, PlaceholderText = profile.Name };
        var icon = new TextBox { Text = draft.ModpackIcon, PlaceholderText = "https://example.org/icon.png" };
        var summary = new TextBox { Text = draft.ModpackSummary };
        var description = new TextBox
        {
            Text = draft.ModpackDescription, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 100,
            PlaceholderText = L("MVL 导入时优先显示这段介绍，留空时显示摘要。",
                "MVL shows this description on import and falls back to the summary when empty.")
        };
        var authors = new TextBox { Text = string.Join(", ", draft.ModpackAuthors ?? []) };
        var tags = new TextBox { Text = string.Join(", ", draft.ModpackTags ?? []) };
        var website = new TextBox { Text = draft.ModpackWebsite, PlaceholderText = "https://example.org" };
        var details = Fields(
            (L("整合包名称", "Pack name"), name),
            (L("整合包 ID", "Pack ID"), id),
            (L("整合包图标链接", "Pack icon URL"), icon),
            (L("摘要", "Summary"), summary),
            (L("整合包介绍", "Pack description"), description),
            (L("作者（用逗号分隔）", "Authors (comma-separated)"), authors),
            (L("标签（用逗号分隔）", "Tags (comma-separated)"), tags),
            (L("整合包官网", "Pack website"), website));
        details.Children.Insert(2, new TextBlock
        {
            Text = L("留空使用实例的默认 ID。MVL 会把不同 ID 识别为不同整合包。",
                "Leave blank to use the instance's default ID. MVL treats different IDs as separate packs."),
            TextWrapping = TextWrapping.Wrap
        });
        var tabs = IconTabs((L("发布", "Publishing"), "Globe", publishing), (L("整合包信息", "Pack details"), "Package", details));
        ui.OpenForm(L("整合包设置 · ", "Modpack settings · ") + profile.Name, tabs, () => apply(publisher, draft with
        {
            Enabled = publisher.Settings.Enabled,
            ModpackId = id.Text,
            ModpackName = name.Text,
            ModpackIcon = icon.Text,
            ModpackSummary = summary.Text,
            ModpackDescription = description.Text,
            ModpackAuthors = SplitList(authors.Text),
            ModpackTags = SplitList(tags.Text),
            ModpackWebsite = website.Text
        }));
    }

    private static string[]? SplitList(string? text)
    {
        var values = (text ?? "").Split([',', '，', ';', '；'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return values.Length == 0 ? null : values.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
