using System.CommandLine;
using System.Text.Json;
using Dollop.API;
using Dollop.Plugins.Interface.Desktop.Controllers;
using Dollop.Plugins.Interface.Desktop.RPC;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dollop.Plugins.Interface.Desktop;

public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.Interface.Desktop";

    private IHost? Host;

#if DEBUG
    private readonly Command GenerateTSCommand = new("generate-ts");

    public Plugin()
    {
        var outputArg = new Argument<FileInfo>("output");

        GenerateTSCommand.Arguments.Add(outputArg);
        GenerateTSCommand.SetAction(r =>
        {
            var outputFile = r.GetValue(outputArg) ?? throw new ArgumentException("Output file is required");

            var generator = new TypeScriptGenerator(Host!.Services.GetRequiredService<JsonSerializerOptions>());
            Host.Services.GetRequiredService<IRouter>().GenerateTypes(generator);

            using var writer = outputFile.CreateText();
            writer.Write(generator.ToString());
        });
    }
    public void AddCommands(RootCommand command)
    {
        command.Subcommands.Add(GenerateTSCommand);
    }
#endif

    public void OnRegister(IServiceCollection services)
    {
        services
            .AddSingleton<WindowService>()
            .AddSingleton<IMainThreadLoop>(s => s.GetRequiredService<WindowService>())
            .AddSingleton<IWindowService>(s => s.GetRequiredService<WindowService>())
            .AddSingleton<IRouter, Router>()
            .AddSingleton<IController, SystemController>()
            .AddSingleton<IController, PlayerController>()
            .AddSingleton<IController, ConnectionController>()
            .AddSingleton<IController, LibraryController>()
            .AddSingleton<IController, SongQueueController>()
            .AddSingleton<IController, FinderController>()
            ;
    }

    public void OnBuilt(IHost host)
    {
        Host = host;
    }
}
