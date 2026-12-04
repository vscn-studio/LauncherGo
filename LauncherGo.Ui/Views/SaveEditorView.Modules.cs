using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using LauncherGo.SaveEditor;

namespace LauncherGo.Ui.Views;

internal sealed partial class SaveEditorView
{
    private void ShowOverview(SaveResult overview)
    {
        var cards = new UniformGrid { Columns = 3, ColumnSpacing = 8, RowSpacing = 6 };
        foreach (var (key, label) in new[] { ("playerdata", T("PlayersCount")), ("chunk", T("Chunks")), ("mapregion", T("RegionsCount")) })
        {
            var row = overview.Rows.FirstOrDefault(r => Equals(r[0], key));
            var content = new StackPanel { Spacing = 2 };
            content.Children.Add(new TextBlock { Text = label, TextTrimming = TextTrimming.CharacterEllipsis });
            content.Children.Add(new TextBlock { Text = row?[1] is long count ? count.ToString("N0", _language.CurrentCulture) : "—",
                FontSize = 18, FontWeight = FontWeight.SemiBold });
            var card = new Border { Padding = new Thickness(10, 5), CornerRadius = new CornerRadius(4), Child = content };
            card.Classes.Add("saveSummary");
            cards.Children.Add(card);
        }
        ModuleInput.Content = cards;
        ShowResult(overview);
    }

    private void BrowserPage()
    {
        _ = Work(_save.Tables, names =>
        {
            if (names.Length == 0) return;
            var tables = Choices(ModuleTools, T("Table"), names);
            var search = Input(ModuleTools, L("搜索", "Search"));
            var fields = new ComboBox { MaxWidth = 180 };
            var editor = Bar(); Inspector.Content = editor;
            editor.Children.Add(Named(fields, T("Field")));
            var value = Input(editor, T("Value"), width: 270);
            object?[]? row = null;
            int offset = 0, shown = 0;
            var previous = new Stack<int>();
            void Cell()
            {
                if (row == null || fields.SelectedIndex < 0 || fields.SelectedIndex >= row.Length) return;
                var item = row[fields.SelectedIndex];
                value.Text = item is byte[] b ? Convert.ToHexString(b.AsSpan(0, Math.Min(b.Length, 512))) : SaveResult.Display(item);
                value.IsReadOnly = !_save.Editing || item is byte[];
            }
            fields.SelectionChanged += (_, _) => Cell();
            Task Fetch()
            {
                var name = (string)tables.SelectedItem!; string filter = search.Text ?? "";
                return Work(t => _save.Browse(name, filter, offset, t), r =>
                {
                    row = null; value.Clear(); shown = r.Rows.Count; _exportTable = name; _exportFilter = filter;
                    _select = record => { row = record; Cell(); };
                    fields.ItemsSource = r.Columns; fields.SelectedIndex = 0; ShowResult(r);
                    ResultStatus.Text += $"  [{(shown > 0 ? offset + 1 : 0)}–{offset + shown}]";
                });
            }
            tables.SelectionChanged += async (_, _) => { previous.Clear(); offset = 0; await Fetch(); };
            Action(ModuleTools, L("搜索", "Search"), () => { previous.Clear(); offset = 0; return Fetch(); });
            Action(ResultActions, "‹", () => { if (previous.TryPop(out int last)) offset = last; return Fetch(); });
            Action(ResultActions, "›", () => { if (_result?.Truncated == true) { previous.Push(offset); offset += shown; } return Fetch(); });
            Action(ModuleTools, T("Schema"), async () =>
            {
                string table = (string)tables.SelectedItem!;
                await Work(t => _save.DescribeTable(table, t), r => { row = null; _select = null; _exportTable = null; ShowResult(r); });
            });
            Action(editor, T("ApplyValue"), async () =>
            {
                if (_exportTable == null || fields.SelectedItem is not string col || row == null) return;
                var table = _exportTable; var original = row; string input = value.Text ?? "";
                if (original[fields.SelectedIndex] is byte[]) return;
                await Work(t => { _save.EditCell(table, col, original, input, t); return true; }, _ => { });
                if (string.IsNullOrEmpty(ResultStatus.Text)) await Fetch();
            }, _save.Editing);
            Action(editor, T("Blob"), () =>
            {
                if (row != null && fields.SelectedIndex >= 0 && row[fields.SelectedIndex] is byte[] data) ShowBlob(data);
                return Task.CompletedTask;
            });
            Action(editor, T("ReplaceBlob"), async () =>
            {
                if (_exportTable is not { } table || fields.SelectedItem is not string column || row is not { } original ||
                    fields.SelectedIndex < 0 || original[fields.SelectedIndex] is not byte[]) return;
                if (await Pick("bin") is not { } path || !await Confirm(T("ReplaceBlob"), $"{table}.{column}\n{path}")) return;
                await Work(t => { _save.EditCell(table, column, original, "", t, File.ReadAllBytes(path)); return true; }, _ => { });
                if (string.IsNullOrEmpty(ResultStatus.Text)) await Fetch();
            }, _save.Editing);
            AddExport();
            // The schema load has completed. Dispatch the first page after Work releases the toolbar.
            Avalonia.Threading.Dispatcher.UIThread.Post(async () => { if (_module == 1 && !_closed) await Fetch(); });
        });
    }

    private void ShowBlob(byte[] data)
    {
        var pane = new StackPanel { Spacing = 4 };
        var bar = Bar(); pane.Children.Add(bar);
        var preview = new TextBox { IsReadOnly = true, AcceptsReturn = true, Height = 108, TextWrapping = TextWrapping.Wrap };
        Named(preview, T("Blob")); pane.Children.Add(preview);
        int offset = 0;
        void Display()
        {
            var lines = new List<string>();
            for (int i = offset; i < Math.Min(data.Length, offset + 256); i += 16)
                lines.Add($"{i:X8}   {Convert.ToHexString(data.AsSpan(i, Math.Min(16, data.Length - i)))}");
            preview.Text = string.Join(Environment.NewLine, lines);
        }
        Action(bar, "‹", () => { offset = Math.Max(0, offset - 256); Display(); return Task.CompletedTask; });
        Action(bar, "›", () => { if (offset + 256 < data.Length) offset += 256; Display(); return Task.CompletedTask; });
        Action(bar, L("导出", "Export"), async () =>
        {
            if (await Destination("bin", "blob") is { } p) await Work(_ => { WriteNew(p, s => s.Write(data)); return p; }, x => ResultStatus.Text = x);
        });
        Action(bar, L("关闭", "Close"), () => { ModuleInput.Content = null; return Task.CompletedTask; });
        Display(); ModuleInput.Content = pane;
    }

    private void PlayersPage()
    {
        var uid = Input(ModuleTools, "UUID", width: 190);
        string? loadedPlayer = null;
        string? selectedGroup = null, selectedField = null;
        var bar = Bar(); Inspector.Content = bar;
        var value = Input(bar, T("Value"), width: 260);
        void List(SaveResult r)
        {
            _select = row => uid.Text = row[0]?.ToString();
            loadedPlayer = selectedGroup = selectedField = null; value.Clear(); ShowResult(r);
        }
        Task Details()
        {
            string id = uid.Text ?? "";
            return Work(t => _save.Player(id, t), r =>
            {
                loadedPlayer = id; selectedGroup = selectedField = null; value.Clear();
                _select = row => { selectedGroup = (string?)row[0]; selectedField = (string?)row[1]; value.Text = row[3]?.ToString(); };
                ShowResult(r);
            });
        }
        Action(ModuleTools, T("Players"), () => Work(_save.Players, List));
        Action(ModuleTools, T("Inspect"), Details);
        RecordActions(ModuleTools, "player", () => uid.Text ?? "", () => Work(_save.Players, List));
        Action(ModuleTools, L("删除", "Delete"), async () =>
        {
            var id = uid.Text ?? "";
            if (await Confirm(T("Players"), id))
                await Work(t => { _save.DeletePlayer(id, t); return _save.Players(t); }, List);
        }, _save.Editing);
        Action(bar, T("ApplyValue"), async () =>
        {
            if (loadedPlayer == null || selectedGroup == null || selectedField == null) return;
            var id = loadedPlayer; var group = selectedGroup; var field = selectedField; var v = value.Text ?? "";
            await Change(t => _save.EditPlayer(id, group, field, v, t), t => _save.Player(id, t));
        }, _save.Editing);
        AddExport(); _ = Work(_save.Players, List);
    }

    private void RecordActions(Panel panel, string kind, Func<string> key, Func<Task> refresh)
    {
        Action(panel, T("ExportRecord"), async () =>
        {
            string id = key();
            if (await Destination("json", kind) is { } path)
                await Work(t => { var data = _save.ExportRecord(kind, id, t); WriteNew(path, s => s.Write(data)); return path; }, p => ResultStatus.Text = p);
        });
        Action(panel, T("ImportRecord"), async () =>
        {
            if (await Pick("json") is not { } file || !await Confirm(T("ImportRecord"), file)) return;
            await Work(t => { _save.ImportRecord(kind, File.ReadAllBytes(file), t); return true; }, _ => { });
            if (string.IsNullOrEmpty(ResultStatus.Text)) await refresh();
        }, _save.Editing);
    }

    private void WorldPage()
    {
        string? field = null;
        var edit = Bar(); Inspector.Content = edit;
        var fieldLabel = new TextBlock { VerticalAlignment = VerticalAlignment.Center, MaxWidth = 230, TextTrimming = TextTrimming.CharacterEllipsis };
        edit.Children.Add(fieldLabel);
        var value = Input(edit, T("Value"), width: 240);
        value.IsReadOnly = !_save.Editing;
        _select = r =>
        {
            field = r[0]?.ToString();
            fieldLabel.Text = field != null && T(field) != "SaveIde" + field ? T(field) : field;
            value.Text = r[1]?.ToString();
        };
        Action(edit, T("ApplyValue"), async () =>
        {
            if (field == null) return;
            var selected = field; var v = value.Text ?? "";
            await Change(t => _save.EditWorld(selected, v, t), _save.World);
        }, _save.Editing);
        Action(ModuleTools, L("刷新", "Refresh"), () => Run(_save.World));
        AddExport(); _ = Run(_save.World);
    }

    private void ChunksPage()
    {
        var start = Input(ModuleTools, T("ChunkXYZ") + " [" + ColumnLabel("Dimension") + "]", width: 185);
        var end = Input(ModuleTools, T("EndXYZ"), width: 145);
        int[]? from = null, to = null;
        long offset = 0;
        int shown = 0;
        bool hasNext = false;
        Task List()
        {
            return Work(t => _save.Chunks(from, to, t, offset), r =>
            {
                shown = r.Rows.Count;
                hasNext = r.Truncated;
                _select = row =>
                {
                    string xyz = $"{row[1]} {row[2]} {row[3]}";
                    start.Text = Convert.ToInt32(row[4]) == 0 ? xyz : $"{xyz} {row[4]}";
                };
                ShowResult(r);
                if (shown > 0) ResultStatus.Text += $"  [{offset + 1}–{offset + shown}]";
            });
        }
        var previous = new Stack<long>();
        Action(ModuleTools, L("搜索", "Search"), () =>
        {
            var a = string.IsNullOrWhiteSpace(start.Text) ? null : SaveSession.ParseCoordinates(start.Text, allowDimension: true);
            var b = string.IsNullOrWhiteSpace(end.Text) ? null : SaveSession.ParseCoordinates(end.Text, allowDimension: true);
            from = a; to = b; offset = 0; previous.Clear();
            return List();
        });
        Action(ResultActions, "‹", () =>
        {
            if (!previous.TryPop(out long last)) return Task.CompletedTask;
            offset = last;
            return List();
        });
        Action(ResultActions, "›", () =>
        {
            if (!hasNext) return Task.CompletedTask;
            previous.Push(offset); offset += shown;
            return List();
        });
        Action(ModuleTools, T("Inspect"), () =>
        {
            var coords = SaveSession.ParseCoordinates(start.Text ?? "", allowDimension: true);
            return Work(t => _save.Chunk(coords, t), r => { _select = null; ShowResult(r); });
        });
        var bar = Bar(); Inspector.Content = bar;
        foreach (bool regen in new[] { false, true })
        {
            var title = regen ? T("Regenerate") : L("删除", "Delete");
            Action(bar, title, async () =>
            {
                var coords = SaveSession.ParseCoordinates(start.Text ?? "", allowDimension: true);
                if (!await Confirm(title, (regen ? T("RegenHint") + "\n" : "") + string.Join(" ", coords))) return;
                await Work(t => { _save.DeleteChunk(coords, regen, t); return true; }, _ => { });
                if (string.IsNullOrEmpty(ResultStatus.Text)) await List();
            }, _save.Editing);
        }
        RecordActions(bar, "chunk", () => start.Text ?? "", List);
        AddExport(); _ = List();
    }

    private void AnalyzerPage()
    {
        var layer = Choices(ModuleTools, T("Layer"), Enum.GetNames<MapLayer>().Select(T).ToArray());
        var y = Input(ModuleTools, "Y", "100", 75);
        var search = Input(ModuleTools, T("BlockCode"), width: 180);
        byte[]? png = null;
        long offset = 0, found = 0;
        async Task Analyze()
        {
            var mode = (MapLayer)layer.SelectedIndex; var query = search.Text?.Trim() ?? "";
            if (!int.TryParse(y.Text, out var at)) throw new FormatException("Y");
            int generation = _generation;
            var progress = new Progress<int>(v => { if (!_closed && generation == _generation && _operation != null) ResultStatus.Text = $"{T("Scan")} {v}%"; });
            await Work(t => _save.Analyze(mode, at, query, t, progress, offset), data =>
            {
                found = data.MatchesFound; _select = null;
                png = data.Png; _image?.Dispose(); _image = new Bitmap(new MemoryStream(data.Png));
                ShowResult(data.Matches);
                var split = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), RowDefinitions = new RowDefinitions("*,Auto"), ColumnSpacing = 8 };
                var map = Named(new Image { Source = _image, Stretch = Stretch.Uniform }, T("Analyzer"));
                split.Children.Add(map);
                var table = _table!;
                ModuleOutput.Content = null; Grid.SetColumn(table, 1); split.Children.Add(table);
                split.SizeChanged += (_, e) =>
                {
                    bool stacked = e.NewSize.Width < 640;
                    split.ColumnDefinitions[1].Width = stacked ? new GridLength(0) : GridLength.Star;
                    split.RowDefinitions[1].Height = stacked ? GridLength.Star : new GridLength(0);
                    Grid.SetColumn(table, stacked ? 0 : 1);
                    Grid.SetRow(table, stacked ? 1 : 0);
                };
                ModuleOutput.Content = split;
                ResultStatus.Text += $"  ·  X {data.OriginX} / Z {data.OriginZ}  ·  1 px = {data.Scale}  ·  {T("Cached")} {data.Reused}/{data.Scanned}";
                if (found > 0) ResultStatus.Text += $"  [{offset + 1}–{offset + data.Matches.Rows.Count}/{found}]";
            });
        }
        Action(ModuleTools, T("Scan"), () => { offset = 0; return Analyze(); });
        Action(ResultActions, "‹", () => { if (offset == 0) return Task.CompletedTask; offset = Math.Max(0, offset - 2000); return Analyze(); });
        Action(ResultActions, "›", () => { if (offset + 2000 >= found) return Task.CompletedTask; offset += 2000; return Analyze(); });
        Action(ModuleTools, T("ExportMap"), async () =>
        {
            if (png == null || await Destination("png", "terrain") is not { } file) return;
            await Work(_ => { WriteNew(file, s => s.Write(png)); return file; }, p => ResultStatus.Text = p);
        });
        var markers = Bar(); Inspector.Content = markers;
        var label = Input(markers, T("Marker")); var location = Input(markers, "X Y Z");
        Task ListMarkers() => Work(_save.Markers, r =>
        {
            _select = row => { label.Text = row[0]?.ToString(); location.Text = $"{row[1]} {row[2]} {row[3]}"; };
            ShowResult(r);
        });
        Action(markers, T("Markers"), ListMarkers);
        foreach (bool remove in new[] { false, true })
            Action(markers, remove ? L("删除", "Delete") : L("添加", "Add"), () =>
            {
                var coords = remove ? new int[3] : SaveSession.ParseCoordinates(location.Text ?? "");
                var marker = new MapMarker(label.Text ?? "", coords[0], coords[1], coords[2]);
                return Change(_ => _save.SetMarker(marker, remove), _save.Markers);
            });
        AddExport();
    }

    private void RepairPage()
    {
        RepairIssue? issue = null;
        Task Scan() => Work(_save.Scan, report =>
        {
            _select = row => issue = report.Issues.FirstOrDefault(i => i.Table == row[0]?.ToString() && i.Key == row[1]?.ToString() && i.Finding == row[2]?.ToString());
            ShowResult(report.Table());
        });
        Action(ModuleTools, T("Scan"), Scan);
        Action(ModuleTools, T("RepairPreview"), async () =>
        {
            if (issue == null || issue.Action == null) { ResultStatus.Text = T("ChooseRepair"); return; }
            string preview = _save.PreviewRepair(issue);
            if (!_save.Editing) { ResultStatus.Text = preview; return; }
            if (await Confirm(T("RepairPreview"), preview))
                await Run(t => _save.ApplyRepair(issue, true, t));
        });
        Action(ModuleTools, T("RestoreRecord"), async () =>
        {
            if (issue == null || await Pick("vcdbs") is not { } backup) return;
            SaveSession.RecordRepair? plan = null;
            await Work(t => _save.PreviewRecordRepair(issue, backup, t), preview => plan = preview);
            if (plan == null) return;
            if (!_save.Editing) { ResultStatus.Text = plan.Preview; return; }
            if (await Confirm(T("RestoreRecord"), plan.Preview)) await Run(t => _save.RestoreRecord(plan, true, t));
        });
        AddExport(); ResultStatus.Text = T("ChooseRepair");
    }

    private void ComparePage()
    {
        var file = Input(ModuleTools, T("SecondSave"), width: 260);
        Action(ModuleTools, L("浏览", "Browse"), async () => { if (await Pick("vcdbs") is { } p) file.Text = p; });
        Action(ModuleTools, T("Compare"), () => { var path = file.Text ?? ""; return Run(t => _save.Compare(path, t)); });
        AddExport();
    }

    private void BackupsPage()
    {
        string? chosen = null;
        SaveResult Versions(CancellationToken t)
        {
            var result = new SaveResult("File", "Bytes", "Date");
            foreach (var path in _save.Backups())
            { t.ThrowIfCancellationRequested(); var f = new FileInfo(path); result.Add(f.Name, f.Length, f.LastWriteTime.ToString("g")); }
            return result;
        }
        _select = row => chosen = Path.Combine(_save.BackupDirectory, (string)row[0]!);
        Action(ModuleTools, T("BackupNow"), () => Change(t => _save.Backup(t), Versions));
        Action(ModuleTools, T("Integrity"), () => { var path = chosen ?? throw new InvalidOperationException(T("SelectRow")); return Run(t => _save.VerifyBackup(path, t)); });
        Action(ModuleTools, T("Restore"), async () =>
        {
            if (chosen is not { } path || !await Confirm(T("Restore"), path)) return;
            await Change(t => _save.Restore(path, t), Versions);
        }, _save.Editing);
        Action(ModuleTools, L("导入", "Import"), async () =>
        {
            if (await Pick("vcdbs") is { } path) await Change(t => _save.ImportBackup(path, t), Versions);
        });
        Action(ModuleTools, L("导出", "Export"), async () =>
        {
            if (chosen is not { } path || await Destination("vcdbs", Path.GetFileNameWithoutExtension(path)) is not { } dest) return;
            await Work(t => { _save.ExportBackup(path, dest, t); return dest; }, p => ResultStatus.Text = p);
        });
        var schedule = Bar(); ModuleInput.Content = schedule;
        schedule.Children.Add(new TextBlock { Text = T("DailyBackup"), VerticalAlignment = VerticalAlignment.Center });
        var time = Input(schedule, "HH:mm", _save.BackupTime() ?? "", 95);
        Action(schedule, L("应用", "Apply"), () => { var input = time.Text; return Change(_ => _save.SetBackupTime(input), Versions); });
        Action(schedule, L("禁用", "Disable"), () => { time.Clear(); return Change(_ => _save.SetBackupTime(null), Versions); });
        Action(ModuleTools, L("刷新", "Refresh"), () => Run(Versions));
        _ = Run(Versions);
    }
}
