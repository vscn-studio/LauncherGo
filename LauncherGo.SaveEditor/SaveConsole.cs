using System.Text.RegularExpressions;

namespace LauncherGo.SaveEditor;

public enum ConsoleMode { Save, SQL, Repair }
public sealed partial class SaveSession
{
    public static readonly string[] Commands = ["save info", "save tables", "save schema", "save stats", "save players",
        "save chunks", "save world", "save check", "save diff \"World_A\" \"World_B\"", "player list", "player info \"PlayerName\"",
        "chunk list", "chunk inspect X Y Z [dimension]", "repair scan", "repair database", "repair report"];

    public SaveResult Execute(ConsoleMode mode, string text, CancellationToken token)
    {
        if (mode == ConsoleMode.SQL) return Sql(text, token);
        var statements = new List<string>();
        int start = 0; bool quoted = false;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '"') quoted = !quoted;
            if (text[i] != ';' || quoted) continue;
            if (!string.IsNullOrWhiteSpace(text[start..i])) statements.Add(text[start..i]);
            start = i + 1;
        }
        if (!string.IsNullOrWhiteSpace(text[start..])) statements.Add(text[start..]);
        if (statements.Count <= 1) return ExecuteOne(mode, statements.FirstOrDefault() ?? "", token);
        var rows = new List<(string Command, string[] Columns, object?[] Values)>();
        var columns = new List<string>();
        bool truncated = false;
        foreach (var statement in statements)
        {
            token.ThrowIfCancellationRequested();
            var table = ExecuteOne(mode, statement, token);
            foreach (string name in table.Columns)
                if (!columns.Contains(name)) columns.Add(name);
            foreach (var row in table.Rows)
            {
                if (rows.Count >= 500) { truncated = true; break; }
                rows.Add((statement.Trim(), table.Columns, row));
            }
            truncated |= table.Truncated;
        }
        var combined = new SaveResult(["Command", .. columns]) { Truncated = truncated };
        foreach (var (command, names, values) in rows)
        {
            var next = new object?[columns.Count + 1];
            next[0] = command;
            for (int i = 0; i < names.Length; i++) next[columns.IndexOf(names[i]) + 1] = values[i];
            combined.Add(next);
        }
        return combined;
    }

    private SaveResult ExecuteOne(ConsoleMode mode, string text, CancellationToken token)
    {
        var parts = new List<string>();
        string input = text.Trim().TrimEnd(';').TrimEnd();
        for (int i = 0; i < input.Length;)
        {
            var m = ArgumentPattern().Match(input, i);
            if (!m.Success) throw new FormatException($"[{i + 1}] {input[i..]}");
            parts.Add(m.Groups[1].Success ? m.Groups[1].Value.Replace("\"\"", "\"") : m.Groups[2].Value);
            i = m.Index + m.Length;
        }
        var command = string.Join(" ", parts.Take(2)).ToLowerInvariant();
        if (mode == ConsoleMode.Repair && !command.StartsWith("repair "))
            throw new FormatException("repair scan; repair database; repair report;");
        return (command, parts.Count) switch
        {
            ("save info", 2) => Overview(token),
            ("save tables", 2) or ("save stats", 2) => Stats(token),
            ("save schema", 2) => Schema(token),
            ("save check", 2) or ("repair scan", 2) => Scan(token).Table(),
            ("repair report", 2) or ("repair database", 2) => LastScan().Table(),
            ("save world", 2) => World(token),
            ("player list", 2) or ("save players", 2) => Players(token),
            ("player info", 3) => Player(FindPlayer(parts[2], token), token),
            ("chunk list", 2) or ("save chunks", 2) => Chunks(null, null, token),
            ("chunk inspect", 5 or 6) => Chunk(ParseCoordinates(string.Join(' ', parts.Skip(2)), allowDimension: true), token),
            ("save diff", 4) => CompareFiles(ResolveSave(parts[2]), ResolveSave(parts[3]), token),
            _ => throw new FormatException($"[{(parts.Count < 2 ? 1 : Math.Max(1, input.IndexOf(parts[1], StringComparison.Ordinal) + 1))}] {string.Join("; ", Commands.Where(c => c.StartsWith(parts.FirstOrDefault() ?? "", StringComparison.OrdinalIgnoreCase)))}")
        };
    }

    private string ResolveSave(string path)
    {
        string file = Path.IsPathRooted(path) ? path : Path.Combine(Path.GetDirectoryName(Source)!, path);
        return !File.Exists(file) && !Path.HasExtension(file) ? file + ".vcdbs" : file;
    }

    private string FindPlayer(string value, CancellationToken token)
    {
        var rows = Players(token).Rows;
        return (string)(rows.FirstOrDefault(r => Equals(r[0], value)) ??
            rows.SingleOrDefault(r => string.Equals((string?)r[1], value, StringComparison.OrdinalIgnoreCase)) ??
            throw new KeyNotFoundException(value))[0]!;
    }

    [GeneratedRegex("""\G\s*(?:"((?:""|[^"])*)"|([^\s";]+))(?=\s|$)""")]
    private static partial Regex ArgumentPattern();
}
