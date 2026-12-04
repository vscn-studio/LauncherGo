using System.Diagnostics;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LauncherGo.Services;

/// <summary>
///     执行实例启动/停止过程中的自动化清理和 Windows 批处理脚本。
/// </summary>
public sealed class AutomationLifecycleService : IAutomationLifecycleService
{
    private static readonly TimeSpan ScriptTimeout = TimeSpan.FromMinutes(10);
    private readonly IAutomationSettingsService _settingsService;
    private readonly ILogger<AutomationLifecycleService> _logger;
    private readonly IAutomationHistory? _history;

    public AutomationLifecycleService(
        IAutomationSettingsService settingsService,
        ILogger<AutomationLifecycleService>? logger = null, IAutomationHistory? history = null)
    {
        _settingsService = settingsService;
        _logger = logger ?? NullLogger<AutomationLifecycleService>.Instance;
        _history = history;
    }

    public async Task ExecuteAsync(
        InstanceProfile profile,
        AutomationScriptTrigger trigger,
        CancellationToken cancellationToken = default)
    {
        if (profile is null)
            throw new ArgumentNullException(nameof(profile));

        var settings = await _settingsService.LoadAsync(profile, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        if (trigger == AutomationScriptTrigger.BeforeStart && settings.ClearCacheBeforeStart)
        {
            await TrackAsync(profile, "清理启动缓存", () => { ClearProfileCache(profile); return Task.CompletedTask; });
        }

        if (!settings.AutomationScriptsEnabled)
            return;

        foreach (var script in (settings.AutomationScripts ?? [])
                     .Where(item => item is not null && item.Enabled && item.Trigger == trigger))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await TrackAsync(profile, $"{script.Trigger} · {script.ScriptPath}",
                () => RunScriptAsync(profile, script, cancellationToken)).ConfigureAwait(false);
        }
    }

    private async Task TrackAsync(InstanceProfile profile, string title, Func<Task> run)
    {
        _history?.Record(profile, title);
        try { await run().ConfigureAwait(false); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _history?.Record(profile, $"{title} · {ex.Message}", LogSeverity.Error);
            throw;
        }
    }

    internal static void ClearProfileCache(InstanceProfile profile)
    {
        var profilePath = WorkspacePathHelper.ResolveProfileDataPath(profile.DirectoryPath);
        if (string.IsNullOrWhiteSpace(profilePath) || !Directory.Exists(profilePath))
            return;

        var cachePath = Path.Combine(profilePath, "Cache");
        if (!Directory.Exists(cachePath))
            return;

        foreach (var file in Directory.EnumerateFiles(cachePath, "*", SearchOption.TopDirectoryOnly))
        {
            File.SetAttributes(file, FileAttributes.Normal);
            File.Delete(file);
        }

        foreach (var directory in Directory.EnumerateDirectories(cachePath, "*", SearchOption.TopDirectoryOnly))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private async Task RunScriptAsync(
        InstanceProfile profile,
        AutomationScript script,
        CancellationToken cancellationToken)
    {
        var path = script.ScriptPath?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            path = Path.GetFullPath(path);
        }
        catch
        {
            _logger.LogWarning("自动化脚本路径无效：{ScriptPath}", path);
            _history?.Record(profile, $"脚本路径无效 · {path}", LogSeverity.Warning);
            return;
        }

        if (!File.Exists(path))
        {
            _logger.LogWarning("找不到自动化脚本：{ScriptPath}", path);
            _history?.Record(profile, $"未找到脚本文件 · {path}", LogSeverity.Warning);
            return;
        }

        var windows = OperatingSystem.IsWindows();
        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (windows ? extension is not (".bat" or ".cmd") : extension != ".sh")
        {
            _logger.LogWarning("当前平台不支持此脚本格式：{ScriptPath}", path);
            _history?.Record(profile, $"平台不支持此脚本 · {path}", LogSeverity.Warning);
            return;
        }

        var commandShell = windows ? Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe" : "/bin/bash";
        var startInfo = new ProcessStartInfo
        {
            FileName = commandShell,
            WorkingDirectory = Path.GetDirectoryName(path) ?? profile.DirectoryPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        if (windows)
        {
            startInfo.ArgumentList.Add("/d");
            startInfo.ArgumentList.Add("/c");
        }
        else startInfo.ArgumentList.Add("--");
        startInfo.ArgumentList.Add(path);

        using var process = new Process { StartInfo = startInfo };
        _logger.LogInformation(
            "执行自动化脚本。ProfileId={ProfileId}, Trigger={Trigger}, ScriptPath={ScriptPath}",
            profile.Id,
            script.Trigger,
            path);

        Task<string>? stdoutTask = null, stderrTask = null;
        string stdout, stderr;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!process.Start())
                throw new InvalidOperationException(ServiceMessages.Format("AutomationLifecycleCouldNotStartAutomationScript", path));
            _logger.LogInformation("Automation script process started. ProfileId={ProfileId}, ProcessId={ProcessId}, Trigger={Trigger}.",
                profile.Id, process.Id, script.Trigger);
            cancellationToken.ThrowIfCancellationRequested();
            stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken).WaitAsync(ScriptTimeout, cancellationToken).ConfigureAwait(false);
            stdout = await stdoutTask.ConfigureAwait(false);
            stderr = await stderrTask.ConfigureAwait(false);
        }
        catch
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (Exception error) { _logger.LogDebug(error, "Automation process cleanup failed. ProfileId={ProfileId}.", profile.Id); }
            // Read tasks may fault independently when a cancelled process closes its pipes.
            if (stdoutTask is not null) _ = ObserveReadAsync(stdoutTask);
            if (stderrTask is not null) _ = ObserveReadAsync(stderrTask);
            throw;
        }
        if (!string.IsNullOrWhiteSpace(stdout))
            _logger.LogInformation("自动化脚本输出：{Output}", stdout.Trim());
        if (!string.IsNullOrWhiteSpace(stderr))
            _logger.LogWarning("自动化脚本错误输出：{Output}", stderr.Trim());
        if (process.ExitCode != 0)
        {
            _history?.Record(profile, $"脚本退出码 {process.ExitCode} · {stderr}", LogSeverity.Error);
            _logger.LogWarning("自动化脚本退出码为 {ExitCode}：{ScriptPath}", process.ExitCode, path);
        }
    }

    private static async Task ObserveReadAsync(Task task)
    {
        try { await task.ConfigureAwait(false); } catch { }
    }
}
