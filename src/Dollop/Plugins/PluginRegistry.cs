using System.Reflection;
using Dollop.API;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins;

class PluginRegistry : IPluginRegistry
{
    private readonly List<IPlugin> Plugins = [];

    public PluginRegistry()
    {
        var pluginsFolder = Path.Join(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "plugins");

        Directory.CreateDirectory(pluginsFolder);

        foreach (var folder in Directory.EnumerateDirectories(pluginsFolder))
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*Plugin*.dll"))
            {
                var loadContext = new PluginLoadContext(file);

                try
                {
                    var assembly = loadContext.LoadFromAssemblyName(new(Path.GetFileNameWithoutExtension(file)!));

                    foreach (var pluginType in assembly.GetExportedTypes().Where(t => t.IsAssignableTo(typeof(IPlugin))))
                    {
                        Console.Error.WriteLine($"Found plugin type {pluginType}");

                        var plugin = (IPlugin)Activator.CreateInstance(pluginType)!;
                        Plugins.Add(plugin);
                    }
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine($"Failed to load plugin at {file}: {e}");
                }
            }
        }
    }

    public void OnBuild(IServiceCollection services)
    {
        foreach (var plugin in Plugins)
        {
            services.AddSingleton(plugin);
            plugin.OnBuild(services);
        }
    }

    public void OnLateBuild(IServiceCollection services)
    {
        foreach (var plugin in Plugins)
        {
            plugin.OnLateBuild(services);
        }
    }
}
