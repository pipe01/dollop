using Dollop.API;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins.Interface.SMTC;

public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.Interface.SMTC";

    public void OnRegister(IServiceCollection services)
    {
        services.AddHostedService<SmtcInterface>();
    }
}
