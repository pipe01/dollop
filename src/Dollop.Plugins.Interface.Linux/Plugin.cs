using Dollop.API;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins.Interface.Linux;

public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.Interface.Linux";

    public void OnRegister(IServiceCollection services)
    {
        services.AddHostedService<LinuxService>();
    }
}
