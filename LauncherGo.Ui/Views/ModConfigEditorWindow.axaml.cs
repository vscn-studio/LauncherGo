using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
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
    private readonly Func<string, Task>? _saveContent;
    public bool WasSaved { get; private set; }

    public ModConfigEditorWindow()
    {
        InitializeComponent();
        AddHandler(PointerPressedEvent, ButtonRipple.OnPointerPressed, RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, OnShortcut, RoutingStrategies.Tunnel);
        Editor.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextEditor.IsModifiedProperty) UpdateDocumentState();
        };
        ActualThemeVariantChanged += (_, _) => Editor.TextArea.TextView.Redraw();
        Opened += (_, _) => Editor.TextArea.Focus();
    }

    public ModConfigEditorWindow(string filePath, bool isChinese, Func<string, Task>? saveContent = null)
        : this()
    {
        _filePath = Path.GetFullPath(filePath);
        _isChinese = isChinese;
        _saveContent = saveContent;

        FilePathText.Text = _filePath;
        Resources["ShellClose"] = T("关闭", "Close");
        Resources["ShellMoveLogSearch"] = T("移动搜索栏", "Move search bar");
        AutomationProperties.SetName(FindButton, T("查找", "Find"));
        AutomationProperties.SetName(SaveButton, T("保存", "Save"));
        ConfigSyntaxColorizer.Install(Editor, Path.GetExtension(_filePath));
        LoadFile();
    }

    private void OnFindClick(object? sender, RoutedEventArgs e) => OpenSearch();

    private void OpenSearch() => ApplicationCommands.Find.Execute(null, Editor.TextArea);

    private async void OnShortcut(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.Control) return;
        if (e.Key == Key.F)
        {
            e.Handled = true;
            OpenSearch();
        }
        else if (e.Key == Key.S)
        {
            e.Handled = true;
            await SaveAsync();
        }
    }

    private void OnEditorTextChanged(object? sender, EventArgs e)
    {
        if (StatusTextBlock != null) StatusTextBlock.IsVisible = false;
    }

    private async void OnSaveClick(object? sender, RoutedEventArgs e) => await SaveAsync();

    private async Task SaveAsync()
    {
        if (_saving || Editor.IsReadOnly || !Editor.IsModified || string.IsNullOrEmpty(_filePath)) return;
        var content = Editor.Text;
        if (!ValidateEditorContent(content)) return;
        try
        {
            _saving = true;
            Editor.IsReadOnly = true;
            SaveButton.IsEnabled = false;
            if (_saveContent == null) WriteFileAtomically(_filePath, content, _encoding);
            else await _saveContent(content);
            WasSaved = true;
            Editor.IsModified = false;
            StatusTextBlock.IsVisible = false;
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
        }
        catch (Exception ex)
        {
            Editor.IsReadOnly = true;
            ShowError(T($"读取失败：{ex.Message}", $"Load failed: {ex.Message}"));
        }
        UpdateDocumentState();
    }

    private bool ValidateEditorContent(string content)
    {
        var extension = Path.GetExtension(_filePath).ToLowerInvariant();

        try
        {
            switch (extension)
            {
                case ".json":
                case ".jsonc":
                {
                    using var document = JsonDocument.Parse(content, new JsonDocumentOptions
                    {
                        AllowTrailingCommas = extension == ".jsonc",
                        CommentHandling = extension == ".jsonc" ? JsonCommentHandling.Skip : JsonCommentHandling.Disallow
                    });
                    break;
                }
                case ".xml":
                    XDocument.Parse(content, LoadOptions.PreserveWhitespace);
                    break;
            }
            return true;
        }
        catch (JsonException ex)
        {
            var line = checked((int)Math.Max(0, ex.LineNumber ?? 0)) + 1;
            var column = GetJsonColumn(content, line, ex.BytePositionInLine ?? 0);
            ReportSyntaxError("JSON", line, column);
            return false;
        }
        catch (XmlException ex)
        {
            ReportSyntaxError("XML", Math.Max(1, ex.LineNumber), Math.Max(1, ex.LinePosition));
            return false;
        }
    }

    private void ReportSyntaxError(string format, int line, int column)
    {
        ShowError(T($"{format} 语法错误：第 {line} 行，第 {column} 列。", $"{format} syntax error at line {line}, column {column}."));
        FocusErrorLocation(line, column);
    }

    private void FocusErrorLocation(int line, int column)
    {
        if (Editor.Document is null)
        {
            return;
        }

        line = Math.Clamp(line, 1, Editor.Document.LineCount);
        var documentLine = Editor.Document.GetLineByNumber(line);
        var offsetInLine = Math.Clamp(column - 1, 0, documentLine.Length);
        var offset = documentLine.Offset + offsetInLine;
        var length = offset < Editor.Document.TextLength ? 1 : 0;

        Editor.Select(offset, length);
        Editor.CaretOffset = offset;
        Editor.Focus();
        Editor.ScrollTo(line, offsetInLine + 1);
    }

    private static int GetJsonColumn(string content, int oneBasedLine, long bytePosition)
    {
        var lineStart = 0;
        for (var line = 1; line < oneBasedLine && lineStart < content.Length; line++)
        {
            var lineEnd = content.IndexOf('\n', lineStart);
            lineStart = lineEnd < 0 ? content.Length : lineEnd + 1;
        }

        var lineEndOffset = content.IndexOfAny(['\r', '\n'], lineStart);
        if (lineEndOffset < 0)
        {
            lineEndOffset = content.Length;
        }

        var targetBytePosition = Math.Max(0, bytePosition);
        var offset = lineStart;
        var consumedBytes = 0L;
        while (offset < lineEndOffset && consumedBytes < targetBytePosition)
        {
            var characterLength = char.IsHighSurrogate(content[offset]) &&
                                  offset + 1 < lineEndOffset &&
                                  char.IsLowSurrogate(content[offset + 1])
                ? 2
                : 1;
            var characterBytes = Encoding.UTF8.GetByteCount(content.AsSpan(offset, characterLength));
            if (consumedBytes + characterBytes > targetBytePosition)
            {
                break;
            }

            consumedBytes += characterBytes;
            offset += characterLength;
        }

        return offset - lineStart + 1;
    }

    private void ShowError(string message)
    {
        StatusTextBlock.Text = message;
        StatusTextBlock.IsVisible = true;
    }

    private void UpdateDocumentState()
    {
        var name = string.IsNullOrWhiteSpace(_filePath) ? T("模组配置", "Mod Configuration") : Path.GetFileName(_filePath);
        Title = (Editor.IsModified ? "* " : "") + name;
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
