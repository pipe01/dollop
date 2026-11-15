using Microsoft.Extensions.DependencyInjection;

namespace Dollop.API;

public interface IPlugin
{
    /// <summary>
    /// The unique ID of the plugin.
    /// </summary>
    string ID { get; }

    /// <summary>
    /// Called when the plugin is being built. This is where you can register services with the DI container.
    /// </summary>
    /// <param name="services">The service collection to register services with.</param>
    void OnBuild(IServiceCollection services) { }

    /// <summary>
    /// Called after all plugins have been built. This is where you can register services that depend on other plugins.
    /// </summary>
    /// <param name="services">The service collection to register services with.</param>
    void OnLateBuild(IServiceCollection services) { }
}
