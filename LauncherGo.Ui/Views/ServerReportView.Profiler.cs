using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Domains.Models;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class ServerReportView
{
    private Control BuildProfiler(ServerPerformanceReport report)
    {
        if (report.Profile is not { } profile)
            return new TextBlock
            {
                Text = L("本报告包含健康指标。点击顶部“性能采样”生成线程、热点函数和调用树。",
                    "This report contains health metrics. Use Run profiler above to collect threads, hotspots and call trees."),
                TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center, MaxWidth = 480, Opacity = 0.7
            };

        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(Heading(L("采样信息", "Profiler summary")));
        panel.Children.Add(Cards(new (string, string)[]
        {
            (L("采样持续时间", "Duration"), Number(profile.DurationSeconds, "s")),
            (L("采样间隔", "Interval"), Number(profile.IntervalMs, "ms")),
            ("Stack Samples", profile.TotalSamples.ToString("N0")),
            ("Managed Samples", profile.ManagedSamples.ToString("N0")),
            ("Managed Share", Percent(profile.ManagedSamples, profile.TotalSamples)),
            (L("线程总数", "Threads"), profile.Threads.Count.ToString("N0"))
        }));
        var threads = profile.Threads.OrderByDescending(thread => thread.Managed).Select(thread => new
        {
            thread.Name, thread.Samples, Managed = Percent(thread.Managed, thread.Samples),
            Parked = Percent(thread.Parked, thread.Samples),
            Native = Percent(Math.Max(0, thread.Samples - thread.Managed - thread.Parked), thread.Samples)
        }).ToArray();
        panel.Children.Add(Heading(L("线程分析", "Threads")));
        panel.Children.Add(Table(threads, Math.Clamp(threads.Length * 36 + 40, 120, 320),
            (L("线程名称", "Thread"), "Name", 300), (L("采样次数", "Samples"), "Samples", 115),
            ("Managed", "Managed", 115), ("Parked", "Parked", 115), ("Other Native", "Native", 130)));

        var hotspots = profile.Threads.SelectMany(thread => thread.Children).SelectMany(node => node.DescendantsAndSelf())
            .Where(node => node.Self > 0).GroupBy(node => (node.Full, node.Module))
            .Select(group => new { Function = group.Key.Full, group.Key.Module, Self = group.Sum(node => node.Self) })
            .OrderByDescending(item => item.Self).Select(item => new
            {
                item.Function, item.Module, item.Self, Share = Percent(item.Self, profile.TotalSamples)
            }).ToArray();
        panel.Children.Add(Heading(L("热点函数", "Top self hotspots")));
        panel.Children.Add(Table(hotspots, Math.Clamp(hotspots.Length * 36 + 40, 120, 360),
            (L("函数名称", "Function"), "Function", 490), (L("所属模块", "Module"), "Module", 210),
            ("Self Samples", "Self", 125), (L("占全部采样", "Share of stack samples"), "Share", 180)));

        panel.Children.Add(Heading(L("模块性能分布", "Module self samples")));
        var modules = profile.Modules.OrderByDescending(module => module.Self).Select(module => new
        {
            module.Name, module.Self, Share = Percent(module.Self, profile.TotalSamples),
            Percentage = profile.TotalSamples > 0 ? module.Self * 100d / profile.TotalSamples : 0
        }).ToArray();
        var moduleTable = Table(modules, Math.Clamp(modules.Length * 36 + 40, 120, 300),
            (L("模块", "Module"), "Name", 350), ("Self Samples", "Self", 125), (L("占比", "Share"), "Share", 110));
        moduleTable.Columns.Add(new DataGridTemplateColumn
        {
            Header = L("采样分布", "Distribution"), Width = new DataGridLength(1, DataGridLengthUnitType.Star), MinWidth = 130,
            CellTemplate = new FuncDataTemplate<object>((_, _) =>
            {
                var bar = new ProgressBar { Height = 8, Minimum = 0, Maximum = 100, VerticalAlignment = VerticalAlignment.Center };
                bar.Bind(ProgressBar.ValueProperty, new Binding("Percentage"));
                return bar;
            })
        });
        panel.Children.Add(moduleTable);
        panel.Children.Add(Heading(L("调用树", "Call tree")));
        panel.Children.Add(BuildCallTree(profile));
        return Scroll(panel);
    }

    internal sealed class CallTreeRow(PerformanceCallNode node, CallTreeRow? parent, long samples)
    {
        public PerformanceCallNode Node { get; } = node;
        public CallTreeRow? Parent { get; } = parent;
        public List<CallTreeRow> Children { get; } = [];
        public bool Expanded { get; set; }
        public int Depth { get; } = parent == null ? 0 : parent.Depth + 1;
        public string Name => Node.Name;
        public string Module => Node.Module;
        public long Total => Node.Total;
        public long Self => Node.Self;
        public string Share => Percent(Total, samples);
        public string ParentShare => Percent(Total, Parent?.Total ?? samples);
        public string SelfShare => Percent(Self, samples);
        public string Path => Parent == null ? Node.Name : Parent.Path + Environment.NewLine + "→ " + Node.Full;
    }

    internal static List<CallTreeRow> CreateCallTree(PerformanceProfile profile)
    {
        CallTreeRow Create(PerformanceCallNode node, CallTreeRow? parent)
        {
            var row = new CallTreeRow(node, parent, profile.TotalSamples);
            foreach (var child in node.Children.OrderByDescending(child => child.Total)) row.Children.Add(Create(child, row));
            return row;
        }
        return profile.Threads.OrderByDescending(thread => thread.Managed).Select(thread => Create(new PerformanceCallNode
        {
            Name = thread.Name, Full = thread.Name, Total = thread.Samples, Children = thread.Children
        }, null)).ToList();
    }

    internal static IEnumerable<CallTreeRow> VisibleCallRows(IEnumerable<CallTreeRow> roots)
    {
        foreach (var row in roots)
        {
            yield return row;
            if (row.Expanded)
                foreach (var child in VisibleCallRows(row.Children)) yield return child;
        }
    }

    private Control BuildCallTree(PerformanceProfile profile)
    {
        var roots = CreateCallTree(profile);
        var all = new List<CallTreeRow>();
        void Collect(IEnumerable<CallTreeRow> rows)
        {
            foreach (var row in rows) { all.Add(row); Collect(row.Children); }
        }
        Collect(roots);
        foreach (var root in roots) root.Expanded = true;
        var selectedPath = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12 };
        var pathInfo = Caption(L("选择调用节点查看完整路径。", "Select a call to inspect its complete path."));
        var table = Table(Array.Empty<CallTreeRow>(), 460, (L("模块", "Module"), "Module", 160),
            (L("含子调用采样", "Total samples"), "Total", 130), (L("占全部采样", "Total share"), "Share", 120),
            (L("占上层采样", "Parent share"), "ParentShare", 125), ("Self Samples", "Self", 120),
            (L("自身占比", "Self share"), "SelfShare", 110), (L("深度", "Depth"), "Depth", 75));
        table.CanUserSortColumns = false;
        void Refresh(CallTreeRow? selected = null)
        {
            var previous = selected ?? table.SelectedItem;
            table.ItemsSource = VisibleCallRows(roots).ToArray();
            table.SelectedItem = previous;
        }
        table.Columns.Insert(0, new DataGridTemplateColumn
        {
            Header = L("函数调用", "Function call"), Width = new DataGridLength(1, DataGridLengthUnitType.Star), MinWidth = 340,
            CellTemplate = new FuncDataTemplate<CallTreeRow>((row, _) =>
            {
                if (row == null) return new Border();
                var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("24,*"),
                    Margin = new Thickness(Math.Min(row.Depth, 12) * 14, 0, 0, 0), ClipToBounds = true };
                var toggle = new Button
                {
                    Width = 22, Height = 24, Padding = new Thickness(2),
                    Content = new LucideIcon { Kind = row.Expanded ? LucideIconKind.ChevronDown : LucideIconKind.ChevronRight, Size = 14 },
                    IsVisible = row.Children.Count > 0, VerticalAlignment = VerticalAlignment.Center
                };
                toggle.Bind(ThemeProperty, new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("RoundStatusIconButton"));
                AutomationProperties.SetName(toggle, L("展开或折叠 ", "Expand or collapse ") + row.Name);
                toggle.Click += (_, e) => { e.Handled = true; row.Expanded = !row.Expanded; Refresh(row); };
                grid.Children.Add(toggle);
                var text = new TextBlock { Text = row.Name, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
                ToolTip.SetTip(text, row.Node.Full);
                Grid.SetColumn(text, 1);
                grid.Children.Add(text);
                return grid;
            })
        });
        table.SelectionChanged += (_, _) =>
        {
            if (table.SelectedItem is not CallTreeRow row) return;
            pathInfo.Text = L($"调用路径 · 深度 {row.Depth} · {row.Depth + 1} 帧（含线程根节点）",
                $"Call path · depth {row.Depth} · {row.Depth + 1} frames including the thread root");
            selectedPath.Text = row.Path;
        };
        var expandAll = ActionButton(L("全部展开", "Expand all"), () =>
        {
            foreach (var row in all) row.Expanded = true;
            Refresh();
            return Task.CompletedTask;
        });
        var collapseAll = ActionButton(L("全部折叠", "Collapse all"), () =>
        {
            foreach (var row in all) row.Expanded = false;
            Refresh();
            return Task.CompletedTask;
        });
        var hotPath = ActionButton(L("热点路径", "Hot path"), () =>
        {
            foreach (var item in all) item.Expanded = false;
            var current = roots.OrderByDescending(root => root.Total).FirstOrDefault();
            CallTreeRow? leaf = current;
            while (current != null)
            {
                current.Expanded = true;
                leaf = current;
                current = current.Children.MaxBy(child => child.Total);
            }
            Refresh(leaf);
            if (leaf != null) table.ScrollIntoView(leaf, table.Columns[0]);
            return Task.CompletedTask;
        });
        Refresh();
        return new StackPanel { Spacing = 8, Children =
        {
            new WrapPanel { ItemSpacing = 8, LineSpacing = 8, Children = { expandAll, collapseAll, hotPath } },
            Caption(L($"{all.Count - roots.Count:N0} 个函数节点 · 最大深度 {all.Max(row => (int?)row.Depth) ?? 0} · 数据范围为报告已记录的调用帧",
                $"{all.Count - roots.Count:N0} function nodes · maximum depth {all.Max(row => (int?)row.Depth) ?? 0} · recorded call frames")),
            table, pathInfo, new ScrollViewer { Content = selectedPath, MaxHeight = 140 }
        } };
    }
}
