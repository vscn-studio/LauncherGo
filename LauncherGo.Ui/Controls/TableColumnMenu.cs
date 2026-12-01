using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using LauncherGo.Abstractions.Services.I18n;

namespace LauncherGo.Ui.Controls;

internal sealed record TableColumnOption(int Index, string Label, bool Visible);

internal static class TableColumnMenu
{
    public static void Attach(Button button, ILocalizationService language, Func<IEnumerable<TableColumnOption>> options,
        Action<IReadOnlyList<int>, bool> change)
    {
        var flyout = new Flyout();
        flyout.Opening += (_, _) =>
        {
            var columns = options().ToArray();
            var list = new StackPanel { Spacing = 2 };
            var switches = new List<ToggleSwitch>();
            bool changingAll = false;
            foreach (var column in columns)
            {
                var toggle = new ToggleSwitch { IsChecked = column.Visible, OnContent = column.Label, OffContent = column.Label,
                    HorizontalAlignment = HorizontalAlignment.Stretch, Classes = { "Small", "noTooltip" } };
                AutomationProperties.SetName(toggle, column.Label);
                toggle.IsCheckedChanged += (_, _) => { if (!changingAll) change([column.Index], toggle.IsChecked == true); };
                switches.Add(toggle);
                list.Children.Add(toggle);
            }
            var panel = new StackPanel { Spacing = 6 };
            panel.Children.Add(new ScrollViewer { MaxHeight = 282, Content = list });
            var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10 };
            void AddAction(string label, bool visible, int index)
            {
                var action = new Button { Content = label, HorizontalAlignment = index == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right };
                action.Click += (_, _) =>
                {
                    change(columns.Select(c => c.Index).ToArray(), visible);
                    changingAll = true;
                    try { foreach (var toggle in switches) toggle.IsChecked = visible; }
                    finally { changingAll = false; }
                };
                Grid.SetColumn(action, index);
                footer.Children.Add(action);
            }
            AddAction(language.Resolve("隐藏所有", "Hide all"), false, 0);
            AddAction(language.Resolve("显示所有", "Show all"), true, 1);
            panel.Children.Add(footer);
            flyout.Content = panel;
        };
        button.Flyout = flyout;
    }
}
