using System.Text;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using LauncherGo.Services.Logging;
using Xunit;

namespace LauncherGo.Tests;

public sealed class LogBrowserTests
{
    [Theory]
    [InlineData("audit", "Audit", LogSeverity.Information)]
    [InlineData("build", "Build", LogSeverity.Information)]
    [InlineData("chat", "Chat", LogSeverity.Information)]
    [InlineData("debug", "VerboseDebug", LogSeverity.Trace)]
    [InlineData("main", "Server Warning", LogSeverity.Warning)]
    [InlineData("worldgen", "Worldgen", LogSeverity.Information)]
    public void ReadsServerChannels(string channel, string tag, LogSeverity level)
    {
        var raw = $"6.8.2026 01:03:58.132 [{tag}] 示例消息";
        var path = $"server-{channel}.log";
        var entry = Assert.Single(Parse(new(path, "测试实例", "profile-a"), raw));
        Assert.Equal(new DateTime(2026, 8, 6, 1, 3, 58, 132), entry.Timestamp);
        Assert.Equal("profile-a", entry.InstanceId);
        Assert.Equal((level, "测试实例", $"server-{channel}", "测试实例", "示例消息", raw),
            (entry.Level, entry.Source, entry.Category, entry.Object, entry.Message, entry.RawMessage));
        Assert.Null(entry.EventId);
    }

    [Theory]
    [InlineData("\r\n")]
    [InlineData("\n")]
    public void ReadsCurrentAndLegacyLauncherFormatsWithFullStacks(string newline)
    {
        var stack = $"System.IO.IOException: busy{newline}   at Test.Read()";
        var raw = $"[2026-11-30 18:05:20.000 ERR] [Worker-2] [Test] [EventId=42] Read failed. ProfileId=abc.{newline}{stack}";
        var text = $"{raw}{newline}[2026-11-30 18:05:21.012 INF] [-1] [] [old-prefix] OK{newline}";
        var entries = Parse(new("LauncherGo-20261130.log"), text);
        Assert.Equal(2, entries.Count);
        Assert.Equal((LogSeverity.Error, "42", "abc", "Test", "Read failed. ProfileId=abc.", stack, raw),
            (entries[0].Level, entries[0].EventId, entries[0].Object, entries[0].Category,
            entries[0].Message, entries[0].Exception, entries[0].RawMessage));
        Assert.Equal("[old-prefix] OK", entries[1].Message);
        Assert.Equal(Encoding.UTF8.GetByteCount(raw + newline), entries[1].Offset);
    }

    [Fact]
    public void KeepsServerModuleObjectAndEventMetadataWhenPresent()
    {
        const string raw = """30.11.2026 20:00:00 [Warning] [samplemod] Object="world one", EventId=42""";
        var entry = Assert.Single(Parse(new("server-main.log", "实例"), raw));
        Assert.Equal(("samplemod", "world one", "42", raw), (entry.Category, entry.Object, entry.EventId, entry.RawMessage));
    }

    [Fact]
    public void AppendsRepairPartialUtf8AndStackThenDetectReplacementAndDeletion()
    {
        var path = Path.GetTempFileName();
        try
        {
            var cursor = new LogFileCursor();
            var source = new LogFileSource(path, "A");
            const string first = "1.9.2026 00:59:59 [Event] first\n";
            const string raw = "1.9.2026 01:00:00 [Error] 错误";
            var bytes = Encoding.UTF8.GetBytes(first + raw);
            File.WriteAllBytes(path, bytes[..^1]);
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(-1));
            Assert.Equal(2, cursor.Read(source, false, default)!.Entries.Count);
            using (var append = new FileStream(path, FileMode.Append))
            {
                append.Write(bytes[^1..]);
                append.Write("\nSystem.Exception: error\n   at Test.Run()\n1.9.2026 01:00:01 [Event] next\n"u8);
            }
            var change = cursor.Read(source, false, default)!;
            Assert.Equal(Encoding.UTF8.GetByteCount(first), change.ReplaceFrom);
            Assert.Equal(2, change.Entries.Count);
            Assert.Equal(raw + "\nSystem.Exception: error\n   at Test.Run()", change.Entries[0].RawMessage);
            Assert.Null(cursor.Read(source, false, default));
            File.WriteAllText(path, "2.9.2026 02:00:00 [Event] replacement " + new string('x', 500));
            change = cursor.Read(source, false, default)!;
            Assert.Equal(0, change.ReplaceFrom);
            Assert.StartsWith("replacement", Assert.Single(change.Entries).Message);
            File.Delete(path);
            Assert.Empty(cursor.Read(source, false, default)!.Entries);
            Assert.Null(cursor.Read(source, false, default));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void RenamingAnInstanceRefreshesSourceWithoutRequiringNewLogOutput()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "1.9.2026 01:00:00 [Event] ProfileId=other");
            var cursor = new LogFileCursor();
            var source = new LogFileSource(path, "old", "id-1");
            cursor.Read(source, false, default);
            var entry = Assert.Single(cursor.Read(source with { Instance = "renamed" }, false, default)!.Entries);
            Assert.Equal(("renamed", "id-1", "other"), (entry.Source, entry.InstanceId, entry.Object));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void EarlierPagesRestoreAllEntriesWithStableByteOffsets()
    {
        var path = Path.GetTempFileName();
        try
        {
            var lines = Enumerable.Range(0, 4000).Select(i => $"26.8.2026 20:33:02 [Notification] 实例消息 {i}").ToArray();
            File.WriteAllLines(path, lines);
            var source = new LogFileSource(path, "A");
            var cursor = new LogFileCursor();
            var initial = cursor.Read(source, false, default)!.Entries;
            Assert.True(cursor.HasEarlier);
            Assert.True(initial.Count < lines.Length);
            var earlier = cursor.Read(source, true, default)!.Entries;
            Assert.False(cursor.HasEarlier);
            Assert.Equal(lines, earlier.Select(e => e.RawMessage));
            Assert.Equal(initial[^1], earlier[^1]);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void LiveLogCacheUsesABoundedWindowWhileTheFileKeepsGrowing()
    {
        var path = Path.GetTempFileName();
        try
        {
            var cursor = new LogFileCursor();
            var source = new LogFileSource(path, "A");
            var cached = new List<LogEntry>();
            for (int batch = 0; batch < 24; batch++)
            {
                File.AppendAllLines(path, Enumerable.Range(batch * 1000, 1000)
                    .Select(i => $"26.8.2026 20:33:02 [Notification] {i:D5} {new string('x', 100)}"));
                var change = cursor.Read(source, false, default)!;
                cached.RemoveAll(entry => entry.Offset >= change.ReplaceFrom);
                cached.AddRange(change.Entries);
                Assert.InRange(cached[^1].Offset - cached[0].Offset, 0, 1024 * 1024);
                Assert.Contains($"{batch * 1000 + 999:D5}", cached[^1].Message);
            }
            Assert.True(cursor.HasEarlier);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void EarlierHistoryRemainsStableUntilFollowingResumes()
    {
        var directory = Directory.CreateTempSubdirectory("launchergo-log-history-");
        try
        {
            var profile = new InstanceProfile { Id = "a", Name = "A", DirectoryPath = directory.FullName };
            using var tail = new LogTailService();
            var logs = Directory.CreateDirectory(tail.GetLogDirectory(profile));
            var path = Path.Combine(logs.FullName, "server-main.log");
            File.WriteAllLines(path, Enumerable.Range(0, 30_000)
                .Select(i => $"26.8.2026 20:33:02 [Notification] 实例消息 {i:D5}"));
            var session = new LogBrowserSession(tail);
            var initial = Assert.Single(session.ReadInstance(profile, false, default).Changes).Entries;
            var history = session.ReadInstance(profile, true, default);
            var earlier = Assert.Single(history.Changes).Entries;
            Assert.True(earlier[0].Offset < initial[0].Offset);
            File.AppendAllText(path, "26.8.2026 20:33:02 [Notification] new event\n");
            Assert.Empty(session.ReadInstance(profile, false, default).Changes);
            while (history.HasEarlier)
            {
                history = session.ReadInstance(profile, true, default);
                earlier = Assert.Single(history.Changes).Entries;
            }
            Assert.Equal(30_000, earlier.Count);
            Assert.DoesNotContain(earlier, entry => entry.Message == "new event");
            session.FollowLatest();
            var current = session.ReadInstance(profile, false, default);
            var latest = Assert.Single(current.Changes);
            Assert.Equal(0, latest.ReplaceFrom);
            Assert.Equal("new event", latest.Entries[^1].Message);
            Assert.True(current.HasEarlier);
        }
        finally { directory.Delete(true); }
    }

    private static IReadOnlyList<LogEntry> Parse(LogFileSource source, string text)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));
        return LogFileParser.Read(stream, source, 0, stream.Length, default);
    }
}
