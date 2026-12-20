using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.ReleaseCheck.Services;

/// <summary>Déclare les services du plugin auprès de Jellyfin.</summary>
public class ServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddSingleton<ReleaseService>();
        serviceCollection.AddSingleton<TranslationService>();
        serviceCollection.AddSingleton<NotificationService>();
        serviceCollection.AddHostedService(provider => provider.GetRequiredService<NotificationService>());
        serviceCollection.AddHostedService<ScriptInjector>();
    }
}
