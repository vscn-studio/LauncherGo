using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace LauncherGo.PluginSdk;

public static class ExtensionLayout
{
    public static ScrollViewer Page(params Control[] sections)
    {
        var content = new StackPanel { Spacing = 12 };
        foreach (var section in sections) content.Children.Add(section);
        return new ScrollViewer
        {
            Content = content,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
    }

    public static StackPanel Caption(string label, Control field)
    {
        AutomationProperties.SetName(field, label);
        if (field is NumericUpDown) field.HorizontalAlignment = HorizontalAlignment.Left;
        return new StackPanel { Spacing = 4, Children = { new TextBlock { Text = label, Opacity = 0.75 }, field } };
    }

    public static StackPanel Fields(params (string Label, Control Field)[] fields)
    {
        var form = new StackPanel { Spacing = 8 };
        foreach (var (label, field) in fields) form.Children.Add(Caption(label, field));
        return form;
    }

    public static DockPanel Heading(string title, Control? trailing = null)
    {
        var panel = new DockPanel();
        if (trailing != null)
        {
            DockPanel.SetDock(trailing, Dock.Right);
            panel.Children.Add(trailing);
        }
        panel.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
        return panel;
    }
}
