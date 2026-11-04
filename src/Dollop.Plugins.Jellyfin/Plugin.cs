using Dollop.Core.Connection;
using Dollop.Core.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins.Jellyfin;

public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.Jellyfin";

    public void OnBuild(IServiceCollection services)
    {
        services.AddSingleton<IConnection, JellyfinConnection>();
    }
}
