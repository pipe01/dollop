using System.CommandLine;
using System.Text.Json;
using Dollop.API;
using Dollop.Audio;
using Dollop.Plugins;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dollop;

static class Program
{
    // static void Main()
    // {
    //     var thread = new Thread(() =>
    //     {
    //         var app = new PhotinoApplication();
    //         var window = new PhotinoWindow().LoadString("<h1>Hello world</h1>");
    //         app.Run(window);

    //         Console.WriteLine("App run exited");

    //         app.Shutdown();
    //     });

    //     thread.Start();
    //     thread.Join();

    //     Console.WriteLine("Thread exited");
    // }

    static void Main(string[] args)
    {
        var pluginRegistry = new PluginRegistry();

        var rootCommand = new RootCommand();
        pluginRegistry.AddCommands(rootCommand);

        var jsonOpts = new JsonSerializerOptions(JsonSerializerOptions.Default)
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var builder = Host.CreateApplicationBuilder(args);
        builder.Logging.SetMinimumLevel(LogLevel.Debug);
        builder.Logging.ClearProviders();
        builder.Logging.AddSimpleConsole(o =>
        {
            o.TimestampFormat = "HH:mm:ss.fff ";
        });

        builder.Services
            .AddSingleton<IPluginRegistry>(pluginRegistry)
            .AddSingleton<ISettingsFile, SettingsFile>()
            .AddSingleton(typeof(ISettingsSection<>), typeof(SettingsSection<>));

        pluginRegistry.OnRegister(builder.Services);

        builder.Services
            .AddSingleton(jsonOpts)
            .AddSingleton<ILibrary, Library.Library>()
            .AddSingleton<ISongQueue, SongQueue>()
            .AddSingleton<IPlayer, Player>()
            ;

        var host = builder.Build();

        pluginRegistry.OnBuilt(host);

        rootCommand.SetAction(_ => host.RunAsync());
        rootCommand.Parse(args).Invoke();
    }
}
