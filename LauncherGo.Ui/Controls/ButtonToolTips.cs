using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.Ui;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Controls;

public static class ButtonToolTips
{
    private const string GeneratedClass = "automaticTooltip";
    private static bool _initialized;

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        Control.LoadedEvent.AddClassHandler<Button>((button, _) => Update(button));
        Button.ContentProperty.Changed.AddClassHandler<Button, object?>((button, _) => Update(button));
        AutomationProperties.NameProperty.Changed.AddClassHandler<Button, string?>((button, _) => Update(button));
        TextBlock.TextProperty.Changed.AddClassHandler<TextBlock, string?>((text, _) =>
        {
            var button = text.FindAncestorOfType<Button>()
                ?? text.FindAncestorOfType<DockPanel>()?.Children.OfType<Button>().FirstOrDefault();
            if (button?.Classes.Contains(GeneratedClass) == true)
                Update(button);
        });
    }

    public static void Refresh(Button button) => Update(button);

    public static void SetCustomTip(Control control, string? tip, PlacementMode placement = PlacementMode.Top)
    {
        ToolTip.SetTip(control, tip);
        if (string.IsNullOrWhiteSpace(tip))
            return;

        ToolTip.SetPlacement(control, placement);
        ToolTip.SetShowDelay(control, 120);
        ToolTip.SetBetweenShowDelay(control, 800);
        if (placement == PlacementMode.Right)
        {
            ToolTip.SetHorizontalOffset(control, 8);
            ToolTip.SetVerticalOffset(control, 0);
        }
        else
        {
            ToolTip.SetVerticalOffset(control, -6);
        }
    }

    private static void Update(Button button)
    {
        bool sidebarTooltip = button.Classes.Contains("sidebarTooltip");
        if (button.Classes.Contains("noTooltip") || ContainsCloseIcon(button) ||
            (sidebarTooltip && !button.Classes.Contains("sidebarCollapsed")))
        {
            if (button.Classes.Contains(GeneratedClass))
                SetCustomTip(button, null);
            button.Classes.Remove(GeneratedClass);
            return;
        }

        if (ToolTip.GetTip(button) is not null && !button.Classes.Contains(GeneratedClass)) return;

        var contentLabel = GetContentLabel(button);
        var tip = AutomationProperties.GetName(button);
        if (string.IsNullOrWhiteSpace(tip))
            tip = GetSortLabel(button) ?? contentLabel ?? GetIconLabel(button) ?? GetButtonName(button);
        if (string.IsNullOrWhiteSpace(tip)) return;

        if (!sidebarTooltip && contentLabel is not null &&
            string.Equals(contentLabel.Trim(), tip.Trim(), StringComparison.Ordinal))
        {
            SetCustomTip(button, null);
            button.Classes.Remove(GeneratedClass);
            return;
        }

        SetCustomTip(button, tip.Trim(), sidebarTooltip ? PlacementMode.Right : PlacementMode.Top);
        button.Classes.Add(GeneratedClass);
    }

    private static bool ContainsCloseIcon(Button button) =>
        button.Content is LucideIcon { Kind: LucideIconKind.X } ||
        button.GetVisualDescendants().OfType<LucideIcon>().Any(icon => icon.Kind == LucideIconKind.X);

    private static string? GetSortLabel(Button button)
    {
        if (!button.Classes.Contains("sort") || button.FindAncestorOfType<DockPanel>() is not { } panel)
            return null;
        var label = panel.Children.OfType<TextBlock>().Select(text => text.Text?.Trim())
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text));
        if (label is null) return null;
        var language = ServiceLocator.GetRequiredService<ILocalizationService>();
        return language.Resolve($"按{label}排序", $"Sort by {label}");
    }

    private static string? GetContentLabel(Button button)
    {
        if (button.Content is string text) return text;
        if (button.Content is TextBlock textBlock && !string.IsNullOrWhiteSpace(textBlock.Text))
            return textBlock.Text;
        if (button.Content is not Control content) return null;
        return content.GetVisualDescendants().OfType<TextBlock>()
            .Select(text => text.Text?.Trim())
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text));
    }

    private static string? GetIconLabel(Button button)
    {
        var icon = (button.Content as LucideIcon) ??
            button.GetVisualDescendants().OfType<LucideIcon>().FirstOrDefault();
        if (icon is null) return null;

        var language = ServiceLocator.GetRequiredService<ILocalizationService>();
        var labels = icon.Kind switch
        {
            LucideIconKind.PanelLeftClose => ("收起侧栏", "Collapse sidebar"),
            LucideIconKind.PanelLeftOpen => ("展开侧栏", "Expand sidebar"),
            LucideIconKind.Columns3 => ("显示列", "Show columns"),
            LucideIconKind.ListFilter => ("筛选", "Filter"),
            LucideIconKind.Copy => ("复制", "Copy"),
            LucideIconKind.FolderOpen => ("打开目录", "Open folder"),
            LucideIconKind.RefreshCw => ("刷新", "Refresh"),
            LucideIconKind.ListChecks => ("检查版本", "Check versions"),
            LucideIconKind.Import => ("导入", "Import"),
            LucideIconKind.Save => ("保存", "Save"),
            LucideIconKind.Pencil => ("编辑", "Edit"),
            LucideIconKind.Trash => ("删除", "Delete"),
            LucideIconKind.Download => ("下载", "Download"),
            LucideIconKind.Replace => ("替换", "Replace"),
            LucideIconKind.ArrowUp or LucideIconKind.ArrowDown => ("排序", "Sort"),
            LucideIconKind.Play => ("启动服务器", "Start server"),
            LucideIconKind.Power => ("切换服务器状态", "Toggle server"),
            LucideIconKind.ArrowDownToLine => ("跟随最新日志", "Follow latest logs"),
            LucideIconKind.ClockArrowLeft => ("加载更早日志", "Load earlier logs"),
            LucideIconKind.ChevronUp => ("收起", "Collapse"),
            LucideIconKind.ChevronDown => ("展开", "Expand"),
            LucideIconKind.Search => ("搜索", "Search"),
            LucideIconKind.Bell => ("通知", "Notifications"),
            LucideIconKind.Wrench => ("故障排查", "Troubleshooting"),
            LucideIconKind.Settings => ("设置", "Settings"),
            LucideIconKind.Terminal => ("终端", "Terminal"),
            LucideIconKind.Puzzle => ("模组", "Mods"),
            LucideIconKind.Package => ("版本", "Versions"),
            LucideIconKind.Server => ("实例", "Instances"),
            _ => default
        };
        return labels == default ? null : language.Resolve(labels.Item1, labels.Item2);
    }

    private static string? GetButtonName(Button button)
    {
        if (string.IsNullOrWhiteSpace(button.Name)) return null;
        var name = button.Name;
        if (name.EndsWith("Button", StringComparison.Ordinal)) name = name[..^"Button".Length];
        return name.Length == 0 ? null : name;
    }
}
