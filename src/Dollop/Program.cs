using System.CommandLine;
using System.Text.Json;
using Dollop.API;
using Dollop.Audio;
using Dollop.Connection;
using Dollop.Desktop;
using Dollop.Desktop.RPC;
using Dollop.Library;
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
        var generateTsOption = new Option<FileInfo>("--generate-ts");

        var rootCommand = new RootCommand();
        rootCommand.Options.Add(generateTsOption);

        var parsedArgs = rootCommand.Parse(args);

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

        var pluginRegistry = new PluginRegistry();

        builder.Services
            .AddSingleton<IPluginRegistry>(pluginRegistry)
            .AddSingleton<ISettingsFile, SettingsFile>()
            .AddSingleton(typeof(ISettingsSection<>), typeof(SettingsSection<>));

        pluginRegistry.OnBuild(builder.Services);

        builder.Services
            .AddSingleton<IWindowService, WindowService>()
            .AddHostedService(sp => sp.GetRequiredService<IWindowService>())
            .AddSingleton(jsonOpts)
            .AddSingleton<IRouter, Router>()
            .AddSingleton<ILibrary, Library.Library>()
            .AddSingleton<ISongQueue, SongQueue>()
            .AddSingleton<IPlayer, PlayerController>()
            .AddSingleton(sp => (IController)sp.GetRequiredService<IPlayer>())
            .AddSingleton<IController, ConnectionController>()
            .AddSingleton<IController, LibraryController>()
            .AddSingleton<CurrentLibraryProvider>()
            ;

        pluginRegistry.OnLateBuild(builder.Services);

        var host = builder.Build();

        if (parsedArgs.GetValue(generateTsOption) is FileInfo file)
        {
            var generator = new TypeScriptGenerator(jsonOpts);
            host.Services.GetRequiredService<IRouter>().GenerateTypes(generator);

            using var writer = file.CreateText();
            writer.Write(generator.ToString());

            return;
        }

        host.Run();
    }
}
