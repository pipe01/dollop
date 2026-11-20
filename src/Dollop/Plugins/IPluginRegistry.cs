using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dollop.Plugins;

public interface IPluginRegistry
{
    void OnRegister(IServiceCollection services);
    void OnBuilt(IHost host);
}
