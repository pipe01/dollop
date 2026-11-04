using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins;

public interface IPlugin
{
    string ID { get; }

    void OnBuild(IServiceCollection services) { }
}
