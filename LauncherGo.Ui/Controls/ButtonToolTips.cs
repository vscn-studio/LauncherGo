using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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
        ToolTipPositioning.Initialize();
        // Only hovered standalone labels need a preview binding. Buttons own their caption and any explicit hint.
        TextBlock.PointerEnteredEvent.AddClassHandler<TextBlock>((label, _) =>
        {
            if (TableTextTip.GetEnabled(label) || ToolTip.GetTip(label) != null ||
                label.GetVisualAncestors().Any(v => v is Button or TextBox or ToolTip || v is Control c && ToolTip.GetTip(c) != null)) return;
            TableTextTip.SetEnabled(label, true);
        });
        Control.LoadedEvent.AddClassHandler<Button>((button, _) => Update(button));
        Button.ContentProperty.Changed.AddClassHandler<Button, object?>((button, _) => Update(button));
        AutomationProperties.NameProperty.Changed.AddClassHandler<Button, string?>((button, _) => Update(button));
        ToolTip.TipProperty.Changed.AddClassHandler<Button>((button, _) => button.Classes.Remove(GeneratedClass));
        TextBlock.TextProperty.Changed.AddClassHandler<TextBlock, string?>((text, _) =>
        {
            var button = text.FindAncestorOfType<Button>();
            if (button?.Classes.Contains(GeneratedClass) == true)
                Update(button);
        });
    }

    public static void Refresh(Button button) => Update(button);

    public static void SetCustomTip(Control control, string? tip, PlacementMode placement = PlacementMode.Top)
    {
        if (string.IsNullOrWhiteSpace(tip))
        {
            if (ToolTip.GetIsOpen(control)) ToolTip.SetIsOpen(control, false);
            control.ClearValue(ToolTip.TipProperty);
            if (control is Button button) Update(button);
            return;
        }
        ToolTipPositioning.Prefer(control, placement);
        ToolTip.SetShowDelay(control, 120);
        ToolTip.SetBetweenShowDelay(control, 800);
        ToolTip.SetTip(control, tip);
    }

    private static void Update(Button button)
    {
        if (TableTextTip.OwnsTip(button)) TableTextTip.SetEnabled(button, false);
        bool sidebarTooltip = button.Classes.Contains("sidebarTooltip");
        var icon = button.Content as LucideIcon ?? (button.Content as Control)?.GetVisualDescendants().OfType<LucideIcon>().FirstOrDefault();
        if (button is CheckBox || button.Name?.StartsWith("PART_", StringComparison.OrdinalIgnoreCase) == true ||
            button is RepeatButton && (button.FindAncestorOfType<ScrollBar>() != null || button.FindAncestorOfType<ButtonSpinner>() != null) ||
            button.Classes.Contains("noTooltip") || button.Classes.Contains("settingsNav") || button.Classes.Contains("sort") ||
            icon?.Kind is LucideIconKind.X or LucideIconKind.Copy or LucideIconKind.Trash ||
            (sidebarTooltip && !button.Classes.Contains("sidebarCollapsed")))
        {
            if (button.Classes.Contains(GeneratedClass)) button.ClearValue(ToolTip.TipProperty);
            button.Classes.Remove(GeneratedClass);
            if (button.Name?.StartsWith("PART_", StringComparison.OrdinalIgnoreCase) != true &&
                (GetContentLabel(button) != null || button is ToggleSwitch) && ToolTip.GetTip(button) == null)
                TableTextTip.SetEnabled(button, true);
            return;
        }

        if (ToolTip.GetTip(button) is not null && !button.Classes.Contains(GeneratedClass)) return;

        var contentLabel = GetContentLabel(button);
        var tip = AutomationProperties.GetName(button);
        if (string.IsNullOrWhiteSpace(tip))
            tip = contentLabel ?? GetIconLabel(icon);
        if (string.IsNullOrWhiteSpace(tip) || !sidebarTooltip && contentLabel is not null &&
            string.Equals(contentLabel.Trim(), tip.Trim(), StringComparison.Ordinal))
        {
            if (button.Classes.Contains(GeneratedClass)) button.ClearValue(ToolTip.TipProperty);
            button.Classes.Remove(GeneratedClass);
            if (contentLabel != null) TableTextTip.SetEnabled(button, true);
            return;
        }

        SetCustomTip(button, tip.Trim(), sidebarTooltip ? PlacementMode.Right : PlacementMode.Top);
        button.Classes.Add(GeneratedClass);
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

    private static string? GetIconLabel(LucideIcon? icon)
    {
        if (icon is null) return null;

        var language = ServiceLocator.GetRequiredService<ILocalizationService>();
        var labels = icon.Kind switch
        {
            LucideIconKind.Columns3 => ("显示列", "Show columns"),
            LucideIconKind.ListFilter => ("筛选", "Filter"),
            LucideIconKind.FolderOpen => ("打开目录", "Open folder"),
            LucideIconKind.RefreshCw => ("刷新", "Refresh"),
            LucideIconKind.ListChecks => ("检查版本", "Check versions"),
            LucideIconKind.Import => ("导入", "Import"),
            LucideIconKind.Save => ("保存", "Save"),
            LucideIconKind.Pencil => ("编辑", "Edit"),
            LucideIconKind.Download => ("下载", "Download"),
            LucideIconKind.Replace => ("替换", "Replace"),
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
}
