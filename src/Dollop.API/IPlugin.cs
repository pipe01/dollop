using Microsoft.Extensions.DependencyInjection;

namespace Dollop.API;

public interface IPlugin
{
    string ID { get; }

    void OnBuild(IServiceCollection services) { }
}
