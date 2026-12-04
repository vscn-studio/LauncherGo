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

    private void OnTroubleTargetChanged(object? sender, SelectionChangedEventArgs e) => ResetInstanceDiagnostic();

    private void ResetInstanceDiagnostic()
    {
        _diagnosticRequest++;
        _checkingInstance = false;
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
            result.Add("serverconfig.json · " + L($"JSON 语法错误，第 {ex.LineNumber + 1} 行，字节位置 {ex.BytePositionInLine + 1}",
                $"Invalid JSON at line {ex.LineNumber + 1}, byte {ex.BytePositionInLine + 1}"));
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
        lines.Add("");
        if (profile != null) lines.AddRange(await InspectInstanceAsync(profile));
        else lines.Add(L("尚未选择实例", "No instance selected"));
        return string.Join(Environment.NewLine, lines);
    }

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

    private void OnTroubleLogs(object? sender, RoutedEventArgs e)
    {
        var profile = TroubleTarget.SelectedItem as InstanceProfile;
        if (sender == ShowServerLogs && profile == null) return;
        OnCloseUtility(sender, e);
        OnNavigate(LogsNav, e);
        LogsPage.ShowSource(sender == ShowServerLogs ? profile!.Id : null);
    }
}
