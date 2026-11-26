using System.CommandLine;
using System.Reflection;
using Dollop.API;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace Dollop.Plugins;

class PluginRegistry : IPluginRegistry
{
    private readonly List<IPlugin> Plugins = [];

    public PluginRegistry()
    {
        var pluginsFolder = Path.Join(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "plugins");

        Directory.CreateDirectory(pluginsFolder);

        int loadedPlugins = 0;
        foreach (var folder in Directory.EnumerateDirectories(pluginsFolder))
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*Plugin*.dll"))
            {
                var loadContext = new PluginLoadContext(file);

                try
                {
                    var assembly = loadContext.LoadFromAssemblyName(new(Path.GetFileNameWithoutExtension(file)!));
                    var types = assembly.GetExportedTypes().Where(t => t.IsAssignableTo(typeof(IPlugin))).ToArray();

                    if (types.Length == 0)
                    {
                        Log.Warning("No plugin types found in {fileName}", file);
                        continue;
                    }

                    if (types.Length > 1)
                    {
                        Log.Warning("Multiple plugin types found in {fileName}, only the first will be loaded", file);
                    }

                    var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
                    Log.Debug("Loading plugin {name} v{version}", assembly.GetName().Name, version);

                    var plugin = (IPlugin)Activator.CreateInstance(types[0])!;
                    Plugins.Add(plugin);

                    loadedPlugins++;
                }
                catch (Exception e)
                {
                    Log.Error("Failed to load plugin at {fileName}: {exception}", file, e);
                }
            }
        }

        Log.Information("Loaded {LoadedPlugins} plugin" + (loadedPlugins == 1 ? "" : "s"), loadedPlugins);
    }

    public void AddCommands(RootCommand command)
    {
        foreach (var plugin in Plugins)
        {
            plugin.AddCommands(command);
        }
    }

    private bool CalledOnRegister;
    public void OnRegister(IServiceCollection services)
    {
        if (CalledOnRegister)
            throw new InvalidOperationException($"{nameof(OnRegister)} has already been called");
        CalledOnRegister = true;

        foreach (var plugin in Plugins)
        {
            services.AddSingleton(plugin);
            plugin.OnRegister(services);
        }
    }

    private bool CalledOnBuilt;
    public void OnBuilt(IHost host)
    {
        if (CalledOnBuilt)
            throw new InvalidOperationException($"{nameof(OnBuilt)} has already been called");
        CalledOnBuilt = true;

        foreach (var plugin in Plugins)
        {
            plugin.OnBuilt(host);
        }
    }
}
