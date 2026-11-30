using LauncherGo.Abstractions.Services;
using LauncherGo.Services.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace LauncherGo.Services.Extensions;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddLauncherGoServices(this IServiceCollection services)
    {
        services.AddSingleton<ILauncherPreferencesService, LauncherPreferencesService>();
        services.AddSingleton<IInstanceProfileService, InstanceProfileService>();
        services.AddSingleton<IInstanceServerConfigService, InstanceServerConfigService>();
        services.AddSingleton<ILogTailService, LogTailService>();
        services.AddTransient<ILogBrowserSession, LogBrowserSession>();
        services.AddSingleton<IServerPackageService, ServerPackageService>();
        services.AddSingleton<IInstanceSaveService, InstanceSaveService>();
        services.AddSingleton<IInstanceModService, InstanceModService>();
        services.AddSingleton<IModUpdateService, ModUpdateService>();
        services.AddSingleton<ILauncherUpdateService, LauncherUpdateService>();
        services.AddSingleton<IServerProcessService>(provider => new ServerProcessService(
            provider.GetRequiredService<IInstanceProfileService>(),
            preferencesService: provider.GetRequiredService<ILauncherPreferencesService>()));
        return services;
    }
}
