using System.CommandLine;
using System.Reflection;
using Dollop.API;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace Dollop.Plugins;

class PluginRegistry : IPluginRegistry
{
    private record Plugin(IPlugin Instance, Assembly Assembly);

    private readonly List<Plugin> Plugins = [];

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
                    var pluginTypes = assembly.GetExportedTypes().Count(t => t.IsAssignableTo(typeof(IPlugin)));

                    switch (pluginTypes)
                    {
                        case 0:
                            Log.Warning("No plugin types found in {fileName}, skipping load", file);
                            break;

                        case > 1:
                            Log.Warning("Multiple plugin types found in {fileName}, skipping load", file);
                            break;

                        default:
                            var type = assembly.GetExportedTypes().First(t => t.IsAssignableTo(typeof(IPlugin)));

                            var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
                            Log.Debug("Loading plugin {name} v{version}", assembly.GetName().Name, version);

                            var plugin = (IPlugin)Activator.CreateInstance(type)!;
                            Plugins.Add(new(plugin, assembly));
                            break;
                    }
                }
                catch (Exception e)
                {
                    Log.Error("Failed to load plugin at {fileName}: {exception}", file, e);
                }
            }
        }

        Log.Information("Loaded {LoadedPlugins} plugin" + (Plugins.Count == 1 ? "" : "s"), Plugins.Count);
    }

    private IEnumerable<Plugin> GetDependencyOrder()
    {
        var visited = new HashSet<Plugin>();

        IEnumerable<Plugin> Visit(Plugin plugin)
        {
            if (visited.Contains(plugin))
                return [];

            visited.Add(plugin);
            return GetDependencies(plugin).SelectMany(Visit).Append(plugin);
        }

        return Plugins.SelectMany(Visit);
    }

    private IEnumerable<Plugin> GetDependencies(Plugin plugin)
    {
        return plugin.Assembly
            .GetReferencedAssemblies()
            .Select(a => Plugins.FirstOrDefault(p => p.Assembly.GetName().Name == a.Name))
            .Where(p => p != null)!;
    }

    public void AddCommands(RootCommand command)
    {
        foreach (var plugin in GetDependencyOrder())
        {
            plugin.Instance.AddCommands(command);
        }
    }

    private bool CalledOnRegister;
    public void OnRegister(IServiceCollection services)
    {
        if (CalledOnRegister)
            throw new InvalidOperationException($"{nameof(OnRegister)} has already been called");
        CalledOnRegister = true;

        foreach (var plugin in GetDependencyOrder())
        {
            services.AddSingleton(plugin);
            plugin.Instance.OnRegister(services);
        }
    }

    private bool CalledOnBuilt;
    public void OnBuilt(IHost host)
    {
        if (CalledOnBuilt)
            throw new InvalidOperationException($"{nameof(OnBuilt)} has already been called");
        CalledOnBuilt = true;

        foreach (var plugin in GetDependencyOrder())
        {
            plugin.Instance.OnBuilt(host);
        }
    }
}
