using Dollop.API;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins.Library.Jellyfin;

public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.Library.Jellyfin";

    void IPlugin.OnRegister(IServiceCollection services)
    {
        services
            .AddSingleton<IConnection<ILibraryProvider>, JellyfinConnection>()
            .AddHostedService<JellyfinInterface>();
    }
}
