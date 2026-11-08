using Dollop.API;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins.Miniaudio;

public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.Miniaudio";

    void IPlugin.OnBuild(IServiceCollection services)
    {
        services.AddSingleton<IAudioPlayer, MiniaudioPlayer>();
    }
}
