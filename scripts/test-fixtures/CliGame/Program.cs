// Exercise the actual ServerHost relay without downloading or redistributing the game.
var directory = args[Array.IndexOf(args, "--dataPath") + 1];
if (args.Contains("--genconfig"))
{
    File.WriteAllText(Path.Combine(directory, "serverconfig.json"), "{}");
    return;
}
var logs = Directory.CreateDirectory(Path.Combine(directory, "Logs"));
void Log(string message) => File.AppendAllText(Path.Combine(logs.FullName, "server-main.log"),
    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [Server Notification] {message}\n");
Log($"Started {Environment.ProcessId}");
while (Console.ReadLine() is { } line)
{
    Log(line);
    if (line == "/fixture-crash") { Environment.ExitCode = 1; break; }
    if (line.TrimStart('/') is "stop") break;
}
