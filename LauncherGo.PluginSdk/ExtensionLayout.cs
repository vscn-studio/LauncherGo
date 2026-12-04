using System.Globalization;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace LauncherGo.PluginSdk;

public sealed record ExtensionTabHeader(string Title, string Icon)
{
    public override string ToString() => Title;
}

public static class ExtensionLayout
{
    public static Func<string, string, string>? Localize { private get; set; }
    public static string L(string chinese, string english) =>
        Localize?.Invoke(chinese, english) ?? (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? chinese : english);

    public static TabControl Tabs(params (string Title, Control Content)[] pages) => new()
    {
        ItemsSource = pages.Select(page => new TabItem { Header = page.Title, Content = page.Content }).ToArray(),
        SelectedIndex = 0
    };

    public static TabControl IconTabs(params (string Title, string Icon, Control Content)[] pages) => new()
    {
        Classes = { "iconTabs" },
        ItemsSource = pages.Select(page =>
        {
            var tab = new TabItem { Header = new ExtensionTabHeader(page.Title, page.Icon), Content = page.Content };
            AutomationProperties.SetName(tab, page.Title);
            tab.Classes.Add("iconTab");
            return tab;
        }).ToArray(),
        SelectedIndex = 0
    };

    public static CheckBox Check(string label, bool initial, Action<bool> change)
    {
        var box = new CheckBox { Content = label, IsChecked = initial };
        box.IsCheckedChanged += (_, _) => change(box.IsChecked == true);
        return box;
    }

    public static ToggleSwitch Switch(string label, bool value, Func<bool, Task> change, Action<Exception> onError)
    {
        var toggle = new ToggleSwitch { IsChecked = value, OnContent = null, OffContent = null, HorizontalAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetName(toggle, label);
        toggle.Click += async (_, _) =>
        {
            toggle.IsEnabled = false;
            try { await change(toggle.IsChecked == true); value = toggle.IsChecked == true; }
            catch (Exception ex) { toggle.IsChecked = value; onError(ex); }
            finally { toggle.IsEnabled = true; }
        };
        return toggle;
    }

    public static CheckBox SelectRow(string label, string id, ISet<string> selection, Action changed)
    {
        var check = new CheckBox { IsChecked = selection.Contains(id), HorizontalAlignment = HorizontalAlignment.Center };
        AutomationProperties.SetName(check, label);
        check.IsCheckedChanged += (_, _) =>
        {
            if (check.IsChecked == true) selection.Add(id);
            else selection.Remove(id);
            changed();
        };
        return check;
    }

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

    public static Control Actions(params Control[] buttons)
    {
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        foreach (var button in buttons) actions.Children.Add(button);
        return actions;
    }

    public static void OpenForm(this ILauncherGoExtensionUi ui, string title, Control fields, Func<Task> submit, string accept = "保存")
    {
        var error = new TextBlock { IsVisible = false, TextWrapping = TextWrapping.Wrap };
        var save = new Button { Content = accept == "保存" ? L("保存", "Save") : accept };
        save.Click += async (_, _) =>
        {
            save.IsEnabled = false;
            error.IsVisible = false;
            try { await submit(); if (save.IsAttachedToVisualTree()) ui.CloseDrawer(); }
            catch (Exception ex) { error.Text = ex.Message; error.IsVisible = true; error.BringIntoView(); }
            finally { save.IsEnabled = true; }
        };
        ui.OpenDrawer(title, new StackPanel { Spacing = 10, Children = { fields, error } }, save);
    }

    public static Control PathField(ILauncherGoExtensionUi ui, string value, string label, Action<string> change, bool directory = false)
    {
        var input = Input(value, change);
        var browse = ui.IconButton("FolderOpen", label, async () =>
        {
            if (await ui.PickPathAsync(label, directory) is { } path) input.Text = path;
        });
        var panel = new DockPanel();
        DockPanel.SetDock(browse, Dock.Right);
        panel.Children.Add(browse);
        panel.Children.Add(input);
        return panel;
    }

    public static TextBox Input(string value, Action<string> change, bool secret = false)
    {
        var input = new TextBox { Text = value, PasswordChar = secret ? '●' : '\0' };
        input.TextChanged += (_, _) => change(input.Text ?? "");
        return input;
    }

    public static NumericUpDown Integer(int value, int min, int max, Action<int> change)
    {
        var input = new NumericUpDown { Minimum = min, Maximum = max, Value = value, FormatString = "0", MinWidth = 100,
            HorizontalAlignment = HorizontalAlignment.Left };
        input.ValueChanged += (_, _) => { if (input.Value is { } number) change((int)number); };
        return input;
    }

    public static ComboBox Choice<T>(IEnumerable<(string Label, T Value)> options, T? selected, Action<T> change)
    {
        var items = options.Select(option => new ComboBoxItem { Content = option.Label, Tag = option.Value }).ToArray();
        var box = new ComboBox { ItemsSource = items, HorizontalAlignment = HorizontalAlignment.Stretch,
            SelectedItem = items.FirstOrDefault(item => Equals(item.Tag, selected)) };
        box.SelectionChanged += (_, _) => { if (box.SelectedItem is ComboBoxItem { Tag: T value }) change(value); };
        return box;
    }

    public static Control EditableRows<T>(ILauncherGoExtensionUi ui, string title, List<T> items,
        (string Title, double Width)[] columns, Func<T, Control[]> fields, Func<T> create)
    {
        var body = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        void Render()
        {
            body.Content = ui.Table([.. columns, (L("操作", "Actions"), 58)], items.Select(item =>
            {
                var remove = ui.IconButton("Trash", L("移除行", "Remove row"), () =>
                {
                    items.Remove(item);
                    Render();
                    return Task.CompletedTask;
                });
                var editors = fields(item);
                foreach (var editor in editors) editor.Classes.Add("tableEditor");
                return (object?[])[.. editors, remove];
            }), 0, L("暂无记录", "No entries"));
        }
        var add = ui.IconButton("Plus", L("添加行", "Add row"), () =>
        {
            items.Add(create());
            Render();
            return Task.CompletedTask;
        });
        Render();
        return new StackPanel { Spacing = 6, Children = { Heading(title, add), body } };
    }

    public static void RefreshWhileVisible(Control page, Func<Task> refresh, TimeSpan interval, Action<Exception> onError)
    {
        bool busy = false;
        var timer = new DispatcherTimer { Interval = interval };
        async void Tick(object? sender, EventArgs e)
        {
            if (busy) return;
            busy = true;
            try { await refresh(); }
            catch (Exception ex) { onError(ex); }
            finally { busy = false; }
        }
        timer.Tick += Tick;
        page.AttachedToVisualTree += (_, _) => { timer.Start(); Tick(null, EventArgs.Empty); };
        page.DetachedFromVisualTree += (_, _) => timer.Stop();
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
