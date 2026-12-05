using LauncherGo.Services;
using LauncherGo.Services.Paths;
using Microsoft.Extensions.Logging;
using Serilog;

namespace LauncherGo.ServerHost;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            if (args is ["--easytier", var workspace])
            {
                using var log = new LoggerConfiguration().MinimumLevel.Debug()
                    .WriteTo.File(Path.Combine(LauncherPathHelper.LogDirectory, "EasyTier-.log"),
                        rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14, shared: true).CreateLogger();
                using var factory = LoggerFactory.Create(builder => builder.AddSerilog(log));
                return await EasyTierNetworkHost.RunAsync(workspace, factory.CreateLogger<EasyTierService>());
            }
            return await ServerProcessRelay.RunAsync(args);
        }
        catch (Exception ex)
        {
            TryWriteFatalLog(ex);
            return 1;
        }
    }

    private static void TryWriteFatalLog(Exception exception)
    {
        try
        {
            var logRoot = LauncherGo.Services.Paths.LauncherPathHelper.LogDirectory;
            Directory.CreateDirectory(logRoot);
            var logPath = Path.Combine(logRoot, $"LauncherGo.ServerHost-{DateTime.Now:yyyyMMdd}.log");
            File.AppendAllText(
                logPath,
                $"[{DateTimeOffset.Now:O}] Fatal ServerHost failure{Environment.NewLine}{exception}{Environment.NewLine}");
        }
        catch
        {
            // A logging failure must not hide the original host exit code.
        }
    }
}
