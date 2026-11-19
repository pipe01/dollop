using Dollop.API;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins.Interface.MPRIS;

public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.Interface.MPRIS";

    public void OnRegister(IServiceCollection services)
    {
        services.AddHostedService<MprisService>();
    }
}
