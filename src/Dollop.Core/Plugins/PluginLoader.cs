using System;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Core.Plugins;

static class PluginLoader
{
    public static void LoadAll(IServiceCollection services)
    {
        var pluginsFolder = Path.Join(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "plugins");

        Directory.CreateDirectory(pluginsFolder);

        foreach (var folder in Directory.EnumerateDirectories(pluginsFolder))
        {
            LoadFolder(services, folder);
        }
    }

    private static void LoadFolder(IServiceCollection services, string folder)
    {
        var loadContext = new PluginLoadContext(folder);

        foreach (var file in Directory.EnumerateFiles(folder, "*Plugin*.dll"))
        {
            try
            {
                var assembly = loadContext.LoadFromAssemblyPath(file);

                foreach (var pluginType in assembly.GetExportedTypes().Where(t => t.IsAssignableTo(typeof(IPlugin))))
                {
                    Console.WriteLine($"Found plugin type {pluginType}");

                    var plugin = (IPlugin)Activator.CreateInstance(pluginType)!;
                    plugin.OnBuild(services);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"Failed to load plugin at {file}: {e}");
            }
        }
    }
}
