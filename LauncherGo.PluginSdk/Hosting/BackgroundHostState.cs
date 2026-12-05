using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Text.Json;

namespace LauncherGo.PluginSdk.Hosting;

public sealed class BackgroundHostState
{
    public int ProcessId { get; set; }
    public long ProcessStartTimeUtcTicks { get; set; }
    public string? LinuxStartId { get; set; }
    public string ExecutablePath { get; set; } = "";
    public DateTimeOffset HeartbeatUtc { get; set; }
    public bool IsRunning { get; set; }
    public string Url { get; set; } = "";
    public string ListenAddress { get; set; } = "";
    public int ListenPort { get; set; }
    public string Error { get; set; } = "";
}

public static class BackgroundHostFiles
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // OS file handles are released after a crash, unlike a named semaphore count.
    public static FileStream AcquireHost(string directory)
    {
        Directory.CreateDirectory(directory);
        return new FileStream(Path.Combine(directory, "host.lock"), FileMode.OpenOrCreate,
            FileAccess.ReadWrite, OperatingSystem.IsWindows() ? FileShare.Read : FileShare.None);
    }

    public static async Task<FileStream> AcquireControlAsync(string directory, CancellationToken token)
    {
        Directory.CreateDirectory(directory);
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                return new FileStream(Path.Combine(directory, "control.lock"), FileMode.OpenOrCreate,
                    FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (DateTime.UtcNow < deadline) { await Task.Delay(100, token); }
        }
    }

    public static T? Read<T>(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return JsonSerializer.Deserialize<T>(stream, JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return default; }
    }

    public static async Task WriteAsync<T>(string path, T state)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(state, JsonOptions));
            for (var attempt = 0; ; attempt++)
            {
                try { File.Move(temporary, path, true); break; }
                catch (IOException) when (attempt < 4) { await Task.Delay(50); }
            }
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public static BackgroundHostState CaptureProcess(Process process, string executablePath) => new()
    {
        ProcessId = process.Id,
        ProcessStartTimeUtcTicks = process.StartTime.ToUniversalTime().Ticks,
        LinuxStartId = ReadLinuxStartId(process.Id),
        ExecutablePath = executablePath
    };

    private static string? ReadLinuxStartId(int pid)
    {
        if (!OperatingSystem.IsLinux()) return null;
        try
        {
            // Field 22 in proc_pid_stat is the start time in clock ticks since boot.
            // The parenthesized process name can itself contain spaces and parentheses.
            string stat = File.ReadAllText($"/proc/{pid}/stat");
            string[] fields = stat[(stat.LastIndexOf(')') + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return fields.Length > 19 && ulong.TryParse(fields[19], out _) ?
                File.ReadAllText("/proc/sys/kernel/random/boot_id").Trim() + "/" + fields[19] : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    public static Process? ResolveProcess(BackgroundHostState state) =>
        ResolveProcess(state.ProcessId, state.ProcessStartTimeUtcTicks, state.ExecutablePath, state.LinuxStartId);

    public static Process? ResolveProcess(int? pid, long startTicks, string executablePath) =>
        ResolveProcess(pid, startTicks, executablePath, null);

    private static Process? ResolveProcess(int? pid, long startTicks, string executablePath, string? linuxStartId)
    {
        if (pid is not > 0 || startTicks <= 0 || string.IsNullOrWhiteSpace(executablePath)) return null;
        Process? process = null;
        try
        {
            process = Process.GetProcessById(pid.Value);
            // Legacy Linux hosts recorded only an estimated UTC boot time. New states
            // compare the kernel's boot and process identities exactly across controllers.
            long tolerance = OperatingSystem.IsLinux() ? TimeSpan.TicksPerSecond : 0;
            bool sameStart = linuxStartId != null ? linuxStartId == ReadLinuxStartId(process.Id) :
                Math.Abs(process.StartTime.ToUniversalTime().Ticks - startTicks) <= tolerance;
            if (sameStart && !process.HasExited &&
                string.Equals(process.MainModule?.FileName, executablePath,
                    OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                return process;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
        process?.Dispose();
        return null;
    }

    public static bool IsListening(string address, int port)
    {
        if (!IPAddress.TryParse(address, out var ip)) return false;
        try { return IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(e => e.Port == port && e.Address.Equals(ip)); }
        catch (NetworkInformationException) { return false; }
    }

    public static bool IsFresh(DateTimeOffset heartbeat) =>
        heartbeat <= DateTimeOffset.UtcNow.AddSeconds(5) && heartbeat >= DateTimeOffset.UtcNow.AddSeconds(-15);
}
