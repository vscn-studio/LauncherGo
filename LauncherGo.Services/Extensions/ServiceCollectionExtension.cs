using LauncherGo.Abstractions.Services;
using LauncherGo.PluginSdk;
using LauncherGo.Services.Logging;
using LauncherGo.Services.Players;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LauncherGo.Services.Extensions;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddLauncherGoServices(this IServiceCollection services)
    {
        services.AddSingleton<ILauncherPreferencesService, LauncherPreferencesService>();
        services.AddSingleton<IExtensionManager, ExtensionManager>();
        services.AddSingleton<InstanceProfileService>();
        services.AddSingleton<IInstanceProfileService>(p => p.GetRequiredService<InstanceProfileService>());
        services.AddSingleton<IStratumService, StratumService>();
        services.AddSingleton<IInstanceServerConfigService, InstanceServerConfigService>();
        services.AddSingleton<ILogTailService, LogTailService>();
        services.AddTransient<ILogBrowserSession, LogBrowserSession>();
        services.AddSingleton<AutomationSettingsService>();
        services.AddSingleton<IAutomationSettingsService>(p => p.GetRequiredService<AutomationSettingsService>());
        services.AddSingleton<IAutomationHistory, AutomationHistory>();
        services.AddSingleton<IAutomationLifecycleService, AutomationLifecycleService>();
        services.AddSingleton<IAutomationService, AutomationService>();
        services.AddSingleton<IPlayerReviewService, PlayerReviewService>();
        services.AddSingleton<IMcpService, McpService>();
        services.AddSingleton<IRemoteControlService, RemoteControlService>();
        services.AddSingleton<IInstanceHookService, InstanceHookService>();
        services.AddSingleton<IServerAuthService, ServerAuthService>();
        services.AddSingleton<IServerTransport, LocalServerTransport>();
        services.AddSingleton<IModListExportService, ModListExportService>();
        services.AddSingleton<IModFileArchiveService, ModFileArchiveService>();
        services.AddSingleton<ServerBridgeStateStore>();
        services.AddSingleton<IServerBridgeService, ServerBridgeService>();
        services.AddSingleton<IServerReportService, ServerReportService>();
        services.AddSingleton<IFrpService, FrpService>();
        services.AddSingleton<IEasyTierService, EasyTierHostService>();
        services.AddSingleton<IServerPackageService, ServerPackageService>();
        services.AddSingleton<IInstanceSaveService, InstanceSaveService>();
        services.AddSingleton<IInstanceModService, InstanceModService>();
        services.AddSingleton<IModVersionHistory, ModVersionHistory>();
        services.AddSingleton<IModUpdateService, ModUpdateService>();
        services.AddSingleton<ILauncherUpdateService, LauncherUpdateService>();
        services.AddSingleton<IServerProcessService>(provider => new ServerProcessService(
            provider.GetRequiredService<IInstanceProfileService>(),
            logger: provider.GetService<ILogger<ServerProcessService>>(),
            serverAuthService: provider.GetRequiredService<IServerAuthService>(),
            serverBridgeService: provider.GetRequiredService<IServerBridgeService>(),
            serverBridgeStateStore: provider.GetRequiredService<ServerBridgeStateStore>(),
            preferencesService: provider.GetRequiredService<ILauncherPreferencesService>(),
            automationLifecycleService: provider.GetRequiredService<IAutomationLifecycleService>(),
            runtimePicker: provider.GetService<IGameRuntimePicker>()));
        return services;
    }
}
