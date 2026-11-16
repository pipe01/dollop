using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dollop.API;

public interface IPlugin
{
    /// <summary>
    /// The unique ID of the plugin.
    /// </summary>
    string ID { get; }

    void AddCommands(RootCommand command) { }

    /// <summary>
    /// Called when the services collection is being built. This is where you can register services with the DI container.
    /// </summary>
    /// <param name="services">The service collection to register services with.</param>
    void OnRegister(IServiceCollection services) { }

    /// <summary>
    /// Called after the services collection has been built. This is where you can perform any additional setup that requires the DI container to be built.
    /// </summary>
    /// <param name="host">The host that has been built.</param>
    void OnBuilt(IHost host) { }
}
