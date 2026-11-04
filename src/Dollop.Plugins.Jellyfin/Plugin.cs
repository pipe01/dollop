using Dollop.Core.Library;
using Dollop.Core.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins.Jellyfin;

public class Plugin : IPlugin
{
    public string ID => "net.pipe01.dollop.JellyfinPlugin";

    public void OnBuild(IServiceCollection services)
    {
        services.AddSingleton<ILibraryProvider, JellyfinLibraryProvider>();
    }
}
