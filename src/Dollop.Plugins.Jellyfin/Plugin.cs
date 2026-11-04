using Dollop.Connection;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins.Jellyfin;

public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.Jellyfin";

    void IPlugin.OnBuild(IServiceCollection services)
    {
        services.AddSingleton<IConnection, JellyfinConnection>();
    }
}
