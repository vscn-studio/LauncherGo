using System.Text;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using AvaloniaEdit;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.Ui.Controls;

namespace LauncherGo.Ui.Views;

public partial class ModConfigEditorWindow : Window
{
    private readonly string _filePath = string.Empty;
    private Encoding _encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
    private readonly bool _isChinese;
    private bool _saving;
    private bool _confirmingClose;
    private bool _discardConfirmed;
    private readonly ConfigDiagnosticMarker _marker;
    private readonly DispatcherTimer _validation = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private int _revision;
    private readonly string _extension = "";
    private readonly Func<string, Task>? _saveContent;
    public bool WasSaved { get; private set; }

    public ModConfigEditorWindow()
    {
        InitializeComponent();
        _marker = new ConfigDiagnosticMarker(Editor);
        _validation.Tick += CheckAfterEdit;
        Closed += (_, _) => { _validation.Stop(); _revision++; };
        AddHandler(PointerPressedEvent, ButtonRipple.OnPointerPressed, RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, OnShortcut, RoutingStrategies.Tunnel);
        Editor.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextEditor.IsModifiedProperty) UpdateDocumentState();
        };
        ActualThemeVariantChanged += (_, _) => Editor.TextArea.TextView.Redraw();
        Opened += (_, _) => Editor.TextArea.Focus();
    }

    public ModConfigEditorWindow(string filePath, bool isChinese, Func<string, Task>? saveContent = null, string? initialContent = null)
        : this()
    {
        _filePath = Path.GetFullPath(filePath);
        _extension = Path.GetExtension(_filePath).ToLowerInvariant();
        _isChinese = isChinese;
        _saveContent = saveContent;

        FilePathText.Text = Path.GetDirectoryName(_filePath);
        ButtonToolTips.SetCustomTip(FileLocation, _filePath);
        Resources["ShellClose"] = T("关闭", "Close");
        Resources["ShellMoveLogSearch"] = T("移动搜索栏", "Move search bar");
        CloseButton.Content = T("关闭", "Close");
        SaveButton.Content = T("保存", "Save");
        ConfigSyntaxColorizer.Install(Editor, _extension);
        if (initialContent == null) LoadFile();
        else
        {
            Editor.Text = initialContent;
            Editor.IsModified = false;
            UpdateDocumentState();
        }
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    private void OnFooterPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private void OnResizePressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginResizeDrag(WindowEdge.SouthEast, e);
    }

    private async void OnShortcut(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.Control) return;
        if (e.Key == Key.F)
        {
            e.Handled = true;
            ApplicationCommands.Find.Execute(null, Editor.TextArea);
        }
        else if (e.Key == Key.S)
        {
            e.Handled = true;
            await SaveAsync();
        }
    }

    private void OnEditorTextChanged(object? sender, EventArgs e)
    {
        if (_marker == null) return;
        _revision++;
        _marker.Show(null, null);
        ProblemPanel.IsVisible = false;
        _validation.Stop();
        if (ConfigDiagnostic.Supports(_extension)) _validation.Start();
    }

    private async void CheckAfterEdit(object? sender, EventArgs e)
    {
        _validation.Stop();
        var revision = _revision;
        var snapshot = Editor.Text;
        var problem = await Task.Run(() => ConfigDiagnostic.Parse(snapshot, _extension));
        if (_revision == revision) PresentProblem(problem, false);
    }

    private async void OnSaveClick(object? sender, RoutedEventArgs e) => await SaveAsync();

    private async Task SaveAsync()
    {
        if (_saving || Editor.IsReadOnly || !Editor.IsModified || string.IsNullOrEmpty(_filePath)) return;
        var content = Editor.Text;
        _validation.Stop();
        _revision++;
        if (ConfigDiagnostic.Parse(content, _extension) is { } problem)
        {
            PresentProblem(problem, true);
            return;
        }
        try
        {
            _saving = true;
            Editor.IsReadOnly = true;
            SaveButton.IsEnabled = false;
            if (_saveContent == null) WriteFileAtomically(_filePath, content, _encoding);
            else await _saveContent(content);
            WasSaved = true;
            Editor.IsModified = false;
            ProblemPanel.IsVisible = false;
        }
        catch (Exception ex)
        {
            ShowError(T($"保存失败：{ex.Message}", $"Save failed: {ex.Message}"));
        }
        finally
        {
            _saving = false;
            Editor.IsReadOnly = false;
            UpdateDocumentState();
        }
    }

    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel || _discardConfirmed || (!_saving && !Editor.IsModified)) return;
        e.Cancel = true;
        if (_saving || _confirmingClose) return;
        _confirmingClose = true;
        try
        {
            _discardConfirmed = await ConfirmationWindow.Ask(this, T("放弃未保存的更改？", "Discard unsaved changes?"),
                Path.GetFileName(_filePath), T("放弃更改", "Discard changes"));
            if (_discardConfirmed) Close();
        }
        finally { _confirmingClose = false; }
    }

    private void LoadFile()
    {
        try
        {
            _encoding = DetectTextEncoding(_filePath);
            Editor.Text = File.ReadAllText(_filePath, _encoding);
            Editor.IsModified = false;
            if (ConfigDiagnostic.Supports(_extension)) _validation.Start();
        }
        catch (Exception ex)
        {
            Editor.IsReadOnly = true;
            ShowError(T($"读取失败：{ex.Message}", $"Load failed: {ex.Message}"));
        }
        UpdateDocumentState();
    }

    private void PresentProblem(ConfigDiagnostic? problem, bool navigate)
    {
        if (problem == null)
        {
            _marker.Show(null, null);
            ProblemPanel.IsVisible = false;
            return;
        }

        var location = Editor.Document.GetLocation(problem.Offset);
        var message = T($"{problem.Format} · 第 {location.Line} 行，第 {location.Column} 列", $"{problem.Format} · Line {location.Line}, column {location.Column}")
            + Environment.NewLine + problem.Reason;
        _marker.Show(problem, message);
        ShowError(message);
        if (!navigate) return;
        Editor.TextArea.Focus();
        Editor.Select(problem.Offset, problem.Length);
        Editor.ScrollTo(location.Line, location.Column);
    }

    private void ShowError(string message)
    {
        StatusTextBlock.Text = message;
        ProblemPanel.IsVisible = true;
    }

    private void UpdateDocumentState()
    {
        var name = string.IsNullOrWhiteSpace(_filePath) ? T("模组配置", "Mod Configuration") : Path.GetFileName(_filePath);
        Title = (Editor.IsModified ? "* " : "") + name;
        FileNameText.Text = Title;
        SaveButton.IsEnabled = Editor.IsModified && !Editor.IsReadOnly && !_saving;
    }

    private string T(string zh, string en)
    {
        try
        {
            return ServiceLocator.GetRequiredService<ILocalizationService>().Resolve(zh, en);
        }
        catch (InvalidOperationException)
        {
            return _isChinese ? zh : en;
        }
    }

    private static Encoding DetectTextEncoding(string filePath)
    {
        Span<byte> bytes = stackalloc byte[4];
        using var stream = File.OpenRead(filePath);
        var count = stream.Read(bytes);

        if (count >= 4 && bytes[0] == 0x00 && bytes[1] == 0x00 && bytes[2] == 0xFE && bytes[3] == 0xFF)
        {
            return new UTF32Encoding(bigEndian: true, byteOrderMark: true);
        }

        if (count >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0x00 && bytes[3] == 0x00)
        {
            return new UTF32Encoding(bigEndian: false, byteOrderMark: true);
        }

        if (count >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        }

        if (count >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return Encoding.BigEndianUnicode;
        }

        if (count >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return Encoding.Unicode;
        }

        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
    }

    private static void WriteFileAtomically(string filePath, string content, Encoding encoding)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new InvalidOperationException("Configuration directory is unavailable.");
        }

        var temporaryPath = Path.Combine(directory, $".{Path.GetFileName(filePath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporaryPath, content, encoding);
            File.Move(temporaryPath, filePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}
