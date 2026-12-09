using Avalonia.Headless;
using Avalonia.Threading;
using AvaloniaEdit.Document;
using LauncherGo.Ui.Controls;
using Xunit;
using Xunit.Abstractions;

namespace LauncherGo.Tests;

[Collection("Localization")]
public sealed class LogMemoryTests(ITestOutputHelper output)
{
    [Fact]
    public async Task ConsoleReleasesPrunedLogTextInsteadOfKeepingUndoHistory()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(ToolTipTypographyTests));
        await session.Dispatch(() =>
        {
            var editor = new LogTextEditor();
            long before = GC.GetTotalMemory(true);
            for (int i = 0; i < 20_000; i++)
                editor.AppendLine($"{i:D5} {new string((char)('a' + i % 26), 1024)}");
            long retained = GC.GetTotalMemory(true) - before;
            output.WriteLine($"Retained managed memory after 20,000 log lines: {retained / 1024d / 1024d:N2} MiB");
            Assert.Equal(1200, editor.Document.LineCount);
            Assert.Contains("19999 ", editor.Text);
            Assert.False(editor.Document.UndoStack.CanUndo);
            Assert.False(editor.Document.UndoStack.CanRedo);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task ReplacingALogDocumentAlsoDisablesItsUndoHistory()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(ToolTipTypographyTests));
        await session.Dispatch(() =>
        {
            var document = new TextDocument("restored");
            document.Insert(document.TextLength, " log");
            Assert.True(document.UndoStack.CanUndo);
            var editor = new LogTextEditor { Document = document };
            editor.AppendLine("next");
            Assert.Equal("restored log" + Environment.NewLine + "next", editor.Text);
            Assert.False(document.UndoStack.CanUndo);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task MainConsoleBatchesBackgroundOutputWhileUiIsBusy()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(ToolTipTypographyTests));
        await session.Dispatch(() =>
        {
            var editor = new LogTextEditor();
            int scheduled = 0;
            ConsoleLogBuffer? buffer = null;
            buffer = new ConsoleLogBuffer(() =>
            {
                Interlocked.Increment(ref scheduled);
                Dispatcher.UIThread.Post(() =>
                    editor.AppendLines(buffer!.Drain().Select(line => line.Line).ToArray()), DispatcherPriority.Background);
            });
            long before = GC.GetTotalMemory(true);
            // Hold the UI thread while the log producer fills the pending buffer.
            Task.Run(() =>
            {
                for (int i = 0; i < 20_000; i++)
                    buffer.Enqueue("selected", $"{i:D5} {new string((char)('a' + i % 26), 1024)}");
            }).GetAwaiter().GetResult();
            long retained = GC.GetTotalMemory(true) - before;
            output.WriteLine($"Retained managed memory with UI blocked after 20,000 lines: {retained / 1024d / 1024d:N2} MiB");
            Assert.Equal(1, scheduled);
            Assert.Empty(editor.Text);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(LogTextEditor.MaxLines, editor.Document.LineCount);
            Assert.StartsWith("18800 ", editor.Text);
            Assert.Contains("19999 ", editor.Text);
            Assert.False(editor.Document.UndoStack.CanUndo);
            buffer.Enqueue("selected", "next batch");
            Assert.Equal(2, scheduled);
            Dispatcher.UIThread.RunJobs();
            Assert.EndsWith("next batch", editor.Text);
        }, CancellationToken.None);
    }

    [Fact]
    public void ConcurrentConsoleLogProducersShareOnePendingFlush()
    {
        int scheduled = 0;
        var buffer = new ConsoleLogBuffer(() => Interlocked.Increment(ref scheduled));
        Parallel.For(0, 20_000, i => buffer.Enqueue($"profile-{i % 7}", $"line-{i}"));
        Assert.Equal(1, scheduled);
        var lines = buffer.Drain();
        Assert.Equal(LogTextEditor.MaxLines, lines.Length);
        Assert.Equal(lines.Length, lines.Select(line => line.Line).Distinct().Count());
        buffer.Enqueue("current", "new output");
        Assert.Equal(2, scheduled);
        Assert.Equal(("current", "new output"), Assert.Single(buffer.Drain()));
        Assert.Empty(buffer.Drain());
    }

    [Fact]
    public async Task BatchedConsoleOutputPreservesLineBreaksAndRetention()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(ToolTipTypographyTests));
        await session.Dispatch(() =>
        {
            var individual = new LogTextEditor();
            var batched = new LogTextEditor();
            for (int batch = 0; batch < 10; batch++)
            {
                var lines = Enumerable.Range(batch * 200, 200)
                    .Select(i => i % 37 == 0 ? $"{i}\r\ncontinued" : i % 23 == 0 ? "" : $"{i}").ToArray();
                foreach (var line in lines) individual.AppendLine(line);
                batched.AppendLines(lines);
            }
            Assert.Equal(individual.Text, batched.Text);
            Assert.Equal(LogTextEditor.MaxLines, batched.Document.LineCount);
            Assert.False(batched.Document.UndoStack.CanUndo);
            batched.AppendLines([]);
            Assert.Equal(individual.Text, batched.Text);
        }, CancellationToken.None);
    }
}
