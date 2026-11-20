using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dollop.API;

/// <summary>
/// Represents a plugin that can be loaded by Dollop. Plugins can register services with the DI container, add commands to the CLI, and perform additional setup after the DI container has been built.
/// 
/// <para>
/// A plugin's methods are called in the following order on startup:
/// <list type="bullet">
///     <item><see cref="AddCommands" /> as soon as the app starts.</item>
///     <item><see cref="OnRegister" /> when building the service collection.</item>
///     <item><see cref="OnBuilt" /> after the service host is built.</item>
/// </list>
/// </para>
/// </summary>
public interface IPlugin
{
    /// <summary>
    /// The unique ID of the plugin.
    /// </summary>
    string ID { get; }

    /// <summary>
    /// Adds commands to the CLI.
    /// </summary>
    /// <param name="command">The root command to add sub-commands to.</param>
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
