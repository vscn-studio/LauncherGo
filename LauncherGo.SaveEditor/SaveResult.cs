using System.Globalization;
using System.Text;
using System.Text.Json;

namespace LauncherGo.SaveEditor;

public sealed class SaveResult(params string[] columns)
{
    public string[] Columns { get; } = columns;
    public List<object?[]> Rows { get; } = [];
    public bool Truncated { get; internal set; }
    public void Add(params object?[] values) => Rows.Add(values);
    public static SaveResult Message(string value)
    {
        var result = new SaveResult("Result");
        result.Add(value);
        return result;
    }

    public static string Display(object? value) => value switch
    {
        null or DBNull => "NULL",
        byte[] blob => $"{blob.Length:N0} B · {Convert.ToHexString(blob.AsSpan(0, Math.Min(32, blob.Length)))}{(blob.Length > 32 ? "…" : "")}",
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? ""
    };

    public void Export(Stream stream, string extension, string? table = null)
        => Export(stream, extension, table, Columns, Rows, Truncated);

    internal static void Export(Stream stream, string extension, string? table, string[] columns, IEnumerable<object?[]> rows, bool truncated)
    {
        using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true);
        string Text(object? value) => value is byte[] bytes ? Convert.ToBase64String(bytes) : Display(value);
        string Csv(object? value) => "\"" + Text(value).Replace("\"", "\"\"") + "\"";
        switch (extension.ToLowerInvariant().TrimStart('.'))
        {
            case "json":
                // Column ordinals also preserve duplicate result-column names.
                JsonSerializer.Serialize(stream, new { columns, rows, truncated });
                break;
            case "sql":
                var target = SaveDatabase.Identifier(table ?? "result");
                if (table == null)
                    writer.WriteLine($"CREATE TABLE {target} ({string.Join(", ", columns.Select(SaveDatabase.Identifier))});");
                foreach (var row in rows)
                    writer.WriteLine($"INSERT INTO {target} ({string.Join(", ", columns.Select(SaveDatabase.Identifier))}) VALUES ({string.Join(", ", row.Select(Literal))});");
                break;
            case "csv":
                writer.WriteLine(string.Join(",", columns.Select(Csv)));
                foreach (var row in rows) writer.WriteLine(string.Join(",", row.Select(Csv)));
                break;
            case "txt":
                writer.WriteLine(string.Join("\t", columns));
                foreach (var row in rows) writer.WriteLine(string.Join("\t", row.Select(Text)));
                break;
            default: throw new ArgumentException("Choose JSON, CSV, SQL or TXT.");
        }
    }

    private static string Literal(object? value) => value switch
    {
        null or DBNull => "NULL",
        byte[] bytes => "X'" + Convert.ToHexString(bytes) + "'",
        string text when text.Contains('\0') => $"CAST(X'{Convert.ToHexString(Encoding.UTF8.GetBytes(text))}' AS TEXT)",
        string text => "'" + text.Replace("'", "''") + "'",
        _ => Display(value)
    };
}
