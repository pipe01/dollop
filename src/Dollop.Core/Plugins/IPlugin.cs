using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Core.Plugins;

public interface IPlugin
{
    string ID { get; }

    void OnBuild(IServiceCollection services) { }
}
