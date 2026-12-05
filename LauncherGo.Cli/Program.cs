using System.Reflection;
using System.Runtime.InteropServices;
using LauncherGo.Abstractions.Services;
using LauncherGo.Services;
using LauncherGo.Services.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LauncherGo.Cli;

internal static class Program
{
    internal const string Help = """
        launchergo-cli [--workspace DIR] [--runtime VERSION] COMMAND

        serve                                    Run the background manager in the foreground
        service status | service reload          Inspect the manager or reload schedules
        package list | package import ARCHIVE    List local versions or import a game server package
        instance list | instance status ID       List instances or inspect one
        instance create NAME VERSION [DIR]       Create an instance from a local vanilla server package
        instance import DIR [VERSION]            Import an existing vanilla instance and its configuration
        instance start|stop|restart ID           Control a game instance
        instance autostart ID on|off             Start this instance when the manager starts
        instance command ID TEXT...              Send a game console command
        logs ID [COUNT]                          Show recent game log entries (default 50)
        mods list ID | mods import ID PATH...    List or import ZIP and directory mods
        mods enable|disable ID MOD VERSION       Change enablement for the next game start
        mods check|update ID MOD                 Check or install the latest release for one mod
        saves list ID | backup ID                List saves or back up the active world
        extensions list | extensions install DIR
        extensions enable|disable|restart EXT    Manage extensions in the running service
        frp list | frp start|stop PROFILE        Manage configured FRP tunnels
        mcp status|start|stop                    Control the configured local MCP server
        agent status|key|rotate|stop             Inspect or configure the HTTPS remote-control agent
        agent start [IP PORT [readonly|manage|hosting]]  Serve this workspace to paired LauncherGo clients
        easytier status|start|stop               Control the configured EasyTier room
        --help | --version

        ID is an instance ID or a unique instance name. Relative paths use the caller's directory.
        LAUNCHERGO_WORKSPACE and LAUNCHERGO_GAME_RUNTIME supply defaults for unattended runs.
        """;

    public static async Task<int> Main(string[] args)
    {
        if (args is ["--check-runtime"]) return 0;
        if (args is [] or ["--help"] or ["-h"] or ["help"]) { Console.WriteLine(Help); return 0; }
        if (args is ["--version"])
        {
            Console.WriteLine(typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0]);
            return 0;
        }
        if (!OperatingSystem.IsLinux()) { Console.Error.WriteLine("launchergo-cli requires Linux."); return 1; }
        using var stopping = new CancellationTokenSource();
        using var term = PosixSignalRegistration.Create(PosixSignal.SIGTERM, ctx => { ctx.Cancel = true; stopping.Cancel(); });
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; stopping.Cancel(); };
        try
        {
            string? workspace = Environment.GetEnvironmentVariable("LAUNCHERGO_WORKSPACE");
            string? runtime = Environment.GetEnvironmentVariable("LAUNCHERGO_GAME_RUNTIME");
            int i = 0;
            while (i < args.Length && args[i] is "--workspace" or "--runtime")
            {
                string option = args[i++];
                if (i == args.Length || string.IsNullOrWhiteSpace(args[i])) throw new ArgumentException($"Missing value for {option}.");
                if (option == "--workspace") workspace = args[i++]; else runtime = args[i++];
            }
            var command = args[i..];
            if (command.Length == 0) throw new ArgumentException("Missing command. See --help.");
            var request = new CliRequest(command, Environment.CurrentDirectory, runtime, !Console.IsInputRedirected);
            var preferences = LauncherPreferencesService.ForWorkspace(workspace);
            workspace = preferences.Load().WorkspaceRoot;
            var control = new CliControl(workspace);
            using var lease = await control.AcquireOrConnectAsync(command is ["serve"], stopping.Token);
            if (lease == null)
                return Print(await control.SendAsync(request, stopping.Token));

            var services = new ServiceCollection().AddLogging(log => log.AddSimpleConsole(options =>
                options.SingleLine = true).SetMinimumLevel(LogLevel.Warning));
            services.Configure<Microsoft.Extensions.Logging.Console.ConsoleLoggerOptions>(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
            services.AddLauncherGoServices();
            services.AddSingleton<ILauncherPreferencesService>(preferences);
            var picker = new CliRuntimePicker(runtime);
            services.AddSingleton<IGameRuntimePicker>(picker);
            await using var provider = services.BuildServiceProvider();
            var commands = new CliCommands(provider, workspace, command is ["serve"]);
            if (command is ["serve"])
            {
                var daemon = new CliDaemon(provider, workspace);
                try
                {
                    await daemon.StartAsync(stopping.Token);
                    Console.Error.WriteLine($"LauncherGo service ready · {workspace}");
                    await control.ListenAsync(commands, picker, stopping.Token);
                }
                catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
                finally { await daemon.DetachAsync(); }
                return 0;
            }
            BackgroundProcessLauncher.WrapperPath = Path.Combine(AppContext.BaseDirectory, "launchergo-child.sh");
            picker.SetRequest(runtime, request.Interactive ? CliRuntimePicker.PromptAsync : null);
            return Print(await commands.ExecuteAsync(request, stopping.Token));
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested) { return 130; }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
    }

    private static int Print(CliReply reply)
    {
        if (reply.Text.Length > 0) (reply.Code == 0 ? Console.Out : Console.Error).WriteLine(reply.Text);
        return reply.Code;
    }
}
