using Dollop.API;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins.Library.Jellyfin;

public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.Library.Jellyfin";

    void IPlugin.OnBuild(IServiceCollection services)
    {
        services.AddSingleton<IConnection, JellyfinConnection>();
    }
}
