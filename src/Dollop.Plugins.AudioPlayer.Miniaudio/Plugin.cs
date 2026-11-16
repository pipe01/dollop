using Dollop.API;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins.AudioPlayer.Miniaudio;

public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.AudioPlayer.Miniaudio";

    void IPlugin.OnRegister(IServiceCollection services)
    {
        services.AddSingleton<IAudioPlayer, MiniaudioPlayer>();
    }
}
