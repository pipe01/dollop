using System.CommandLine;
using System.Text.Json;
using Dollop.Connection;
using Dollop.Desktop;
using Dollop.Desktop.RPC;
using Dollop.Library;
using Dollop.Plugins;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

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
        builder.Services
            .AddSingleton<ISettingsFile, SettingsFile>()
            .AddSingleton(typeof(ISettingsSection<>), typeof(SettingsSection<>));

        PluginLoader.LoadAll(builder.Services);

        builder.Services
            .AddSingleton<IWindowService, WindowService>()
            .AddHostedService(sp => sp.GetRequiredService<IWindowService>())
            .AddSingleton(jsonOpts)
            .AddSingleton<IRouter, Router>()
            .AddSingleton<ILibrary, Library.Library>()
            .AddSingleton<IController, ConnectionController>()
            .AddSingleton<IController, LibraryController>()
            .AddSingleton<CurrentLibraryProvider>()
            ;

        var host = builder.Build();

        if (parsedArgs.GetValue(generateTsOption) is FileInfo file)
        {
            var generator = new TypeScriptGenerator(jsonOpts);
            foreach (var controller in host.Services.GetRequiredService<IRouter>().GetControllers())
            {
                generator.Generate(controller.Value);
            }
            generator.GenerateObject(typeof(RPCRequest));
            generator.GenerateObject(typeof(RPCResponse));

            using var writer = file.CreateText();
            writer.Write(generator.ToString());

            return;
        }

        host.Run();
    }
}
