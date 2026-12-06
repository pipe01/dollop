using Dollop.API;
using Dollop.API.Finder;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins.Finder.Lidarr;

public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.Finder.Lidarr";

    public void OnRegister(IServiceCollection services)
    {
        services
            .AddSingleton<IFinder, LidarrFinder>()
            .AddSingleton<IConnection<IFinder>, LidarrConnection>();
    }
}
