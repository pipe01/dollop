using Microsoft.Extensions.DependencyInjection;

namespace Dollop.API;

public interface IPluginRegistry
{
    void OnBuild(IServiceCollection services);
    void OnLateBuild(IServiceCollection services);
}
