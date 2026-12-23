using Dollop.API;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins.Interface.Windows;

public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.Interface.Windows";

    public void OnRegister(IServiceCollection services)
    {
        services.AddHostedService<SmtcInterface>()
                .AddHostedService<TrayService>();
    }
}
