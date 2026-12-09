using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private int _diagnosticRequest;
    private bool _checkingInstance;
    private int _performanceReportRequest;
    private bool _collectingPerformanceReport;

    private void OnTroubleTargetChanged(object? sender, SelectionChangedEventArgs e) => ResetInstanceDiagnostic();

    private void ResetInstanceDiagnostic()
    {
        _diagnosticRequest++;
        _performanceReportRequest++;
        _checkingInstance = false;
        _collectingPerformanceReport = false;
        SetMaintenanceResult("");
        UpdateTroubleshootingActions();
    }

    private void UpdateTroubleshootingActions()
    {
        var profile = TroubleTarget.SelectedItem as InstanceProfile;
        TroubleTarget.IsEnabled = _profiles.Count > 0;
        CheckInstance.IsEnabled = profile != null && !_checkingInstance;
        ShowServerLogs.IsEnabled = profile != null;
        RestartServer.IsEnabled = CanRestartInstance(profile);
        CollectPerformanceReport.IsEnabled = !_collectingPerformanceReport;
    }

    private bool CanRestartInstance(InstanceProfile? profile) => profile != null && !_serverBusy && !_globalServerBusy &&
        !_serverOperations.ContainsKey(profile.Id) && _serverProcessService.GetCurrentStatus(profile.Id).IsRunning;

    private void SetMaintenanceResult(string text)
    {
        MaintenanceResult.Text = text;
        MaintenanceResultPanel.IsVisible = text.Length > 0;
    }

    private async void OnCheckInstance(object? sender, RoutedEventArgs e)
    {
        if (_checkingInstance || TroubleTarget.SelectedItem is not InstanceProfile profile) return;
        int request = ++_diagnosticRequest;
        _checkingInstance = true;
        UpdateTroubleshootingActions();
        SetMaintenanceResult(L("正在检查…", "Checking…"));
        try
        {
            var report = await Task.Run(() => InspectInstanceAsync(profile));
            if (request == _diagnosticRequest) SetMaintenanceResult(string.Join(Environment.NewLine, report));
        }
        catch (Exception ex) { if (request == _diagnosticRequest) SetMaintenanceResult(ex.Message); }
        finally
        {
            if (request == _diagnosticRequest) { _checkingInstance = false; UpdateTroubleshootingActions(); }
        }
    }

    private async Task<List<string>> InspectInstanceAsync(InstanceProfile profile)
    {
        var result = new List<string> { $"{profile.Name} · {profile.Id}" };
        var status = _serverProcessService.GetCurrentStatus(profile.Id);
        result.Add(status.IsRunning ? L("服务器运行中", "Server running") + (status.ProcessId is int pid ? $" · PID {pid}" : "")
            : L("服务器已停止", "Server stopped"));
        try
        {
            bool available = profile.Engine == ServerEngine.Stratum ? Stratum.GetBuilds().Any(b => b.Build == profile.StratumBuild)
                : _profileService.GetInstalledVersions().Contains(profile.Version, StringComparer.OrdinalIgnoreCase);
            result.Add(L("服务端版本", "Server version") + $" · {EngineLabel(profile)} · " +
                (available ? L("本地可用", "Available locally") : L("缺少服务端，请在版本页下载或导入", "Missing server package. Download or import it on the Versions page.")));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        { result.Add(L("无法读取服务端版本", "Could not inspect server packages") + " · " + ex.Message); }
        result.Add(DirectoryStatus(L("实例目录", "Instance directory"), profile.DirectoryPath));
        result.Add(DirectoryStatus(L("存档目录", "Saves directory"), profile.SaveDirectory));
        try
        {
            // Inspect the original JSON so an invalid port isn't silently replaced by the game default.
            var path = Path.Combine(profile.DirectoryPath, "serverconfig.json");
            await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var json = await JsonDocument.ParseAsync(input);
            if (json.RootElement.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException(L("根节点必须是 JSON 对象", "The root must be a JSON object"));
            int port = 42420;
            if (json.RootElement.TryGetProperty("Port", out var field) &&
                (!int.TryParse(field.ToString(), out port) || port is < 1 or > 65535))
                throw new InvalidDataException(L("Port 必须是 1–65535 的整数", "Port must be an integer from 1 to 65535"));
            result.Add("serverconfig.json · " + L("JSON 和端口有效", "Valid JSON and port"));
            try
            {
                var listeners = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Where(endpoint => endpoint.Port == port).ToArray();
                string state = listeners.Length == 0 ? L("未监听", "No listener")
                    : L("本机监听地址", "Local listeners") + " " + string.Join(", ", listeners.Select(endpoint => endpoint.Address));
                if (listeners.Length > 0 && !status.IsRunning)
                    state += L("（实例已停止，启动前请检查端口占用）", " (instance stopped; check for a port conflict before starting)");
                result.Add($"TCP {port} · {state}");
            }
            catch (Exception ex) when (ex is NetworkInformationException or NotSupportedException)
            { result.Add($"TCP {port} · {ex.Message}"); }
        }
        catch (JsonException ex)
        {
            result.Add("serverconfig.json · " + string.Format(L("JSON 语法错误，第 {0} 行，字节位置 {1}", "Invalid JSON at line {0}, byte {1}"), ex.LineNumber + 1, ex.BytePositionInLine + 1));
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
        { result.Add("serverconfig.json · " + ex.Message); }
        return result;
    }

    private string DirectoryStatus(string label, string path) => $"{label} · {path} · " +
        (Directory.Exists(path) ? L("存在", "Present") : L("目录不存在或无法访问", "Missing or inaccessible"));

    private async Task<string> DiagnosticReportAsync(InstanceProfile? profile)
    {
        var prefs = _preferencesService.Load();
        var lines = new List<string>
        {
            $"LauncherGo {_updates.CurrentVersion} · {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}",
            $"{RuntimeInformation.OSDescription} · {RuntimeInformation.OSArchitecture}",
            $"{RuntimeInformation.FrameworkDescription} ({RuntimeInformation.ProcessArchitecture}) · Avalonia {AvaloniaVersion}",
            DirectoryStatus(L("工作区", "Workspace"), prefs.WorkspaceRoot),
            DirectoryStatus(L("服务端目录", "Server directory"), prefs.ServerDirectory),
            DirectoryStatus(L("实例根目录", "Profiles directory"), prefs.ProfileDirectory)
        };
        try { lines.Add(L("工作区剩余空间", "Workspace free space") + " · " + FormatBytes(WorkspaceDrive(prefs.WorkspaceRoot).AvailableFreeSpace)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        { lines.Add(L("无法读取磁盘信息", "Disk information unavailable") + " · " + ex.Message); }
        lines.AddRange(await BuildPerformanceReportAsync(profile));
        lines.Add("");
        if (profile != null) lines.AddRange(await InspectInstanceAsync(profile));
        else lines.Add(L("尚未选择实例", "No instance selected"));
        return string.Join(Environment.NewLine, lines);
    }

    private async Task<List<string>> BuildPerformanceReportAsync(InstanceProfile? selectedProfile)
    {
        var lines = new List<string>
        {
            L("性能占用（当前采样）", "Performance usage (current sample)"),
            L("工作集反映驻留内存，私有内存反映进程私有提交量。虚拟地址空间包含保留范围，应与 RAM 占用分开看。GC 总分配是进程启动以来的累计值。CPU 使用约 0.5 秒采样，并附累计 CPU 时间。", "Working set reflects resident memory, and private memory reflects process-private committed memory. Virtual address space includes reserved ranges and is reported separately from RAM use. Total GC allocation is cumulative since process start. CPU utilization is sampled for about 0.5 seconds with cumulative CPU time also shown."),
            string.Format(L("逻辑处理器 · {0}", "Logical processors · {0}"), Environment.ProcessorCount)
        };

        ProcessDiagnosticSnapshot? launcher = null;
        int launcherLineIndex = -1;
        long managedHeapBytes = 0;
        bool gcAvailable = false;
        try
        {
            using var current = Process.GetCurrentProcess();
            launcher = ReadProcessSnapshot(current);
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
        {
            lines.Add(L("无法读取启动器进程", "Could not inspect the launcher process") + " · " + ex.Message);
        }

        if (launcher != null)
        {
            lines.Add("");
            lines.Add(L("LauncherGo.App", "LauncherGo.App"));
            launcherLineIndex = lines.Count;
            lines.Add("");
        }

        try
        {
            var gc = GC.GetGCMemoryInfo();
            managedHeapBytes = gc.HeapSizeBytes;
            gcAvailable = true;
            lines.Add("");
            lines.Add(L(".NET 托管内存与 GC", ".NET managed memory and GC"));
            lines.Add(string.Format(L("托管堆 {0} · 碎片 {1} · 已提交 {2}", "Managed heap {0} · Fragmented {1} · Committed {2}"),
                FileSizeLabel(gc.HeapSizeBytes), FileSizeLabel(gc.FragmentedBytes), FileSizeLabel(gc.TotalCommittedBytes)));
            lines.Add(string.Format(L("GC 总分配 {0} · 当前托管内存 {1}", "Total GC allocations {0} · Current managed memory {1}"),
                FileSizeLabel(GC.GetTotalAllocatedBytes(precise: false)), FileSizeLabel(GC.GetTotalMemory(forceFullCollection: false))));
            lines.Add(string.Format(L("GC 内存负载估算 {0} · 可用内存上限 {1}", "GC memory load estimate {0} · Available memory limit {1}"),
                FileSizeLabel(gc.MemoryLoadBytes), FileSizeLabel(gc.TotalAvailableMemoryBytes)));
            lines.Add(string.Format(L("GC 回收次数 Gen0 {0} · Gen1 {1} · Gen2 {2} · 待终结对象 {3}", "GC collections Gen0 {0} · Gen1 {1} · Gen2 {2} · Pending finalizers {3}"),
                GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2), gc.FinalizationPendingCount));
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
        { lines.Add(L("无法读取 .NET GC 信息", "Could not inspect .NET GC information") + " · " + ex.Message); }

        if (launcher != null && gcAvailable)
        {
            lines.Add(string.Format(L("启动器私有内存减托管堆 · 约 {0}（可能包含原生堆、运行时及映射内存等多种来源）",
                "Launcher private memory minus managed heap · approximately {0} (may include native heaps, runtime and mapped memory from multiple sources)"),
                FileSizeLabel(Math.Max(0, launcher.PrivateMemoryBytes - managedHeapBytes))));
        }

        IReadOnlyList<InstanceProfile> profiles;
        try { profiles = _profileService.GetProfiles(); }
        catch { profiles = []; }
        var profileNames = profiles.ToDictionary(p => p.Id, p => p.Name, StringComparer.OrdinalIgnoreCase);
        var statuses = _serverProcessService.GetCurrentStatuses().Where(s => s.IsRunning).ToArray();
        lines.Add("");
        lines.Add(L("运行中的服务端实例", "Running server instances"));
        if (statuses.Length == 0)
            lines.Add(L("无运行中的服务端实例。", "No server instances are running."));
        else
            foreach (var status in statuses)
            {
                var name = status.ProfileId is { Length: > 0 } id && profileNames.TryGetValue(id, out var profileName)
                    ? profileName : status.ProfileId ?? L("未知实例", "Unknown instance");
                var selected = selectedProfile != null && string.Equals(selectedProfile.Id, status.ProfileId, StringComparison.OrdinalIgnoreCase)
                    ? " · " + L("当前选择", "selected") : string.Empty;
                lines.Add(string.Format(L("{0}{1} · PID {2} · 工作集 {3} · CPU {4:F2}% · 在线玩家 {5}", "{0}{1} · PID {2} · Working set {3} · CPU {4:F2}% · Players {5}"),
                    name, selected, status.ProcessId?.ToString() ?? "—", FileSizeLabel(status.MemoryBytes), status.CpuPercent, status.OnlinePlayers));
            }

        lines.Add("");
        lines.Add(L("主机进程工作集排名（前 30）", "Top host processes by working set (first 30)"));
        try
        {
            var snapshots = new List<ProcessDiagnosticSnapshot>();
            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    var snapshot = ReadProcessSnapshot(process);
                    if (snapshot != null) snapshots.Add(snapshot);
                }
            }

            lines.Add(string.Format(L("已读取 {0} 个进程。", "Read {0} processes."), snapshots.Count));
            var largest = snapshots.OrderByDescending(p => p.WorkingSetBytes).Take(30).ToArray();
            await Task.Delay(TimeSpan.FromMilliseconds(500));
            foreach (var snapshot in largest)
            {
                var sampled = SampleProcessCpu(snapshot);
                var label = snapshot.ProcessId == Environment.ProcessId ? "LauncherGo.App" :
                    statuses.FirstOrDefault(s => s.ProcessId == snapshot.ProcessId)?.ProfileId is { Length: > 0 } id && profileNames.TryGetValue(id, out var name)
                        ? name : snapshot.Name;
                lines.Add($"{label} · {FormatProcessSnapshot(sampled)}");
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
        { lines.Add(L("无法读取主机进程列表", "Could not inspect the host process list") + " · " + ex.Message); }

        if (launcher != null && launcherLineIndex >= 0)
            lines[launcherLineIndex] = FormatProcessSnapshot(SampleProcessCpu(launcher));

        return lines;
    }

    private static ProcessDiagnosticSnapshot? ReadProcessSnapshot(Process process)
    {
        try
        {
            process.Refresh();
            var name = process.ProcessName;
            var workingSet = process.WorkingSet64;
            var privateMemory = process.PrivateMemorySize64;
            var virtualMemory = process.VirtualMemorySize64;
            var pagedMemory = process.PagedMemorySize64;
            TimeSpan cpu = TimeSpan.Zero;
            try { cpu = process.TotalProcessorTime; } catch { }
            long cpuSampleTimestamp = Stopwatch.GetTimestamp();
            int threads = 0;
            try { threads = process.Threads.Count; } catch { }
            int? handles = null;
            try { handles = process.HandleCount; } catch { }
            DateTime? started = null;
            try { started = process.StartTime; } catch { }
            return new ProcessDiagnosticSnapshot(name, process.Id, workingSet, privateMemory, virtualMemory, pagedMemory,
                cpu, cpuSampleTimestamp, threads, handles, started);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException or UnauthorizedAccessException)
        { return null; }
    }

    private string FormatProcessSnapshot(ProcessDiagnosticSnapshot snapshot)
    {
        var started = snapshot.StartedAt is { } time ? time.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "—";
        var cpu = snapshot.CpuPercent is { } percent ? $"{percent:F2}%" : "—";
        return string.Format(L("PID {0} · 工作集 {1} · 私有内存 {2} · 虚拟地址空间 {3} · 分页内存 {4} · CPU {5} · 累计 CPU 时间 {6} · 线程 {7} · 句柄 {8} · 启动 {9}",
            "PID {0} · Working set {1} · Private {2} · Virtual address space {3} · Paged {4} · CPU {5} · Cumulative CPU time {6} · Threads {7} · Handles {8} · Started {9}"),
            snapshot.ProcessId, FileSizeLabel(snapshot.WorkingSetBytes), FileSizeLabel(snapshot.PrivateMemoryBytes),
            FileSizeLabel(snapshot.VirtualMemoryBytes), FileSizeLabel(snapshot.PagedMemoryBytes), cpu, FormatDuration(snapshot.CpuTime),
            snapshot.ThreadCount, snapshot.HandleCount?.ToString() ?? "—", started);
    }

    private static ProcessDiagnosticSnapshot SampleProcessCpu(ProcessDiagnosticSnapshot snapshot)
    {
        try
        {
            using var process = Process.GetProcessById(snapshot.ProcessId);
            var current = ReadProcessSnapshot(process);
            if (current is null || current.StartedAt is null || snapshot.StartedAt is null ||
                current.StartedAt != snapshot.StartedAt) return snapshot;
            double sampleSeconds = Stopwatch.GetElapsedTime(snapshot.CpuSampleTimestamp).TotalSeconds;
            if (sampleSeconds <= 0) return snapshot;
            double cpuPercent = (current.CpuTime - snapshot.CpuTime).TotalSeconds / sampleSeconds / Environment.ProcessorCount * 100;
            return snapshot with { CpuPercent = Math.Clamp(cpuPercent, 0, 100) };
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
        { return snapshot; }
    }

    private static string FormatDuration(TimeSpan duration) => duration.TotalDays >= 1
        ? duration.ToString(@"d\.hh\:mm\:ss")
        : duration.ToString(@"hh\:mm\:ss");

    private sealed record ProcessDiagnosticSnapshot(string Name, int ProcessId, long WorkingSetBytes, long PrivateMemoryBytes,
        long VirtualMemoryBytes, long PagedMemoryBytes, TimeSpan CpuTime, long CpuSampleTimestamp, int ThreadCount, int? HandleCount, DateTime? StartedAt,
        double? CpuPercent = null);

    private async void OnExportDiagnostics(object? sender, RoutedEventArgs e)
    {
        var profile = TroubleTarget.SelectedItem as InstanceProfile;
        await RunAction(L("导出诊断报告", "Export diagnostic report"), async () =>
        {
            using var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = L("导出诊断报告", "Export diagnostic report"),
                SuggestedFileName = $"LauncherGo-diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
                DefaultExtension = "txt", FileTypeChoices = [FilePickerFileTypes.TextPlain]
            });
            if (file == null) return;
            var text = await Task.Run(() => DiagnosticReportAsync(profile));
            await using (var stream = await file.OpenWriteAsync())
            {
                if (stream.CanSeek) stream.SetLength(0);
                await using var writer = new StreamWriter(stream);
                await writer.WriteLineAsync(text);
            }
            SetMaintenanceResult(L("诊断报告已导出", "Diagnostic report exported") + " · " + file.Name);
        });
    }

    private async void OnCollectPerformanceReport(object? sender, RoutedEventArgs e)
    {
        if (_collectingPerformanceReport) return;
        var profile = TroubleTarget.SelectedItem as InstanceProfile;
        int request = ++_performanceReportRequest;
        _collectingPerformanceReport = true;
        UpdateTroubleshootingActions();
        SetMaintenanceResult(L("正在采集性能诊断报告…", "Collecting performance diagnostic report…"));
        try
        {
            var report = await Task.Run(() => DiagnosticReportAsync(profile));
            if (request == _performanceReportRequest) SetMaintenanceResult(report);
        }
        catch (Exception ex)
        {
            if (request == _performanceReportRequest) SetMaintenanceResult(ex.Message);
        }
        finally
        {
            if (request == _performanceReportRequest)
            {
                _collectingPerformanceReport = false;
                UpdateTroubleshootingActions();
            }
        }
    }

    private void OnTroubleLogs(object? sender, RoutedEventArgs e)
    {
        var profile = TroubleTarget.SelectedItem as InstanceProfile;
        if (sender == ShowServerLogs && profile == null) return;
        OnCloseUtility(sender, e);
        OnNavigate(LogsNav, e);
        LogsPage.ShowSource(sender == ShowServerLogs ? profile!.Id : null);
    }
}
