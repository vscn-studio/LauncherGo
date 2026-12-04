using Microsoft.Data.Sqlite;

namespace LauncherGo.SaveEditor;

public sealed partial class SaveSession
{
    private static void OriginalSnapshot(string source, string destination, CancellationToken token)
    {
        try { SaveDatabase.Snapshot(source, destination, token); }
        catch (Exception ex) when (ex is IOException || ex is SqliteException { SqliteErrorCode: 11 or 26 })
        {
            // A pager backup can fail on a malformed B-tree. Capture the physical database and
            // committed WAL frames under exclusive file handles before offering page recovery.
            var files = new List<(string Suffix, FileStream Input)>();
            var created = new List<string>();
            var tmp = destination + "." + Guid.NewGuid().ToString("N");
            try
            {
                files.Add(("", new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.None)));
                foreach (var suffix in new[] { "-wal", "-journal" })
                    if (File.Exists(source + suffix)) files.Add((suffix, new FileStream(source + suffix, FileMode.Open, FileAccess.Read, FileShare.None)));
                foreach (var (suffix, input) in files)
                {
                    using var output = new FileStream(tmp + suffix, FileMode.CreateNew);
                    byte[] buffer = new byte[1024 * 128];
                    int n;
                    while ((n = input.Read(buffer)) != 0) { token.ThrowIfCancellationRequested(); output.Write(buffer, 0, n); }
                    output.Flush(true);
                }
                foreach (var (suffix, _) in files.OrderByDescending(f => f.Suffix.Length))
                { File.Move(tmp + suffix, destination + suffix); created.Add(destination + suffix); }
            }
            catch
            {
                foreach (var path in created) File.Delete(path);
                throw;
            }
            finally
            {
                foreach (var (suffix, input) in files) { input.Dispose(); File.Delete(tmp + suffix); }
            }
        }
    }
}
