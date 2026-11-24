using System.CommandLine;
using System.Runtime.InteropServices;
using System.Text.Json;
using Dollop.API;
using Dollop.Audio;
using Dollop.Plugins;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

namespace Dollop;

static class Program
{
    static void Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Is(LogEventLevel.Debug)
            .Enrich.FromLogContext()
            // .WriteTo.Sink()
            .WriteTo.File("log.txt", rollingInterval: RollingInterval.Day)
            .WriteTo.Console(restrictedToMinimumLevel: LogEventLevel.Information)
            .CreateLogger();

        Log.Information(
            "Starting Dollop v{Version} ({Configuration}) on {OS} ({Arch}), {Framework}",
            ThisAssembly.Info.InformationalVersion,
            ThisAssembly.Info.Configuration,
            RuntimeInformation.OSDescription,
            RuntimeInformation.OSArchitecture,
            RuntimeInformation.FrameworkDescription
        );

        try
        {
            var pluginRegistry = new PluginRegistry();

            var rootCommand = new RootCommand();
            pluginRegistry.AddCommands(rootCommand);

            var jsonOpts = new JsonSerializerOptions(JsonSerializerOptions.Default)
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            var builder = Host.CreateApplicationBuilder(args);
            builder.Services.AddSerilog(Log.Logger);

            builder.Services
                .AddSingleton<IPluginRegistry>(pluginRegistry)
                .AddSingleton<ISettingsFile, SettingsFile>()
                .AddSingleton<IMediaCacheManager, MediaCacheManager>()
                .AddSingleton<IAudioDecoder, VorbisDecoderFactory>()
                .AddSingleton(typeof(ISettingsSection<>), typeof(SettingsSection<>));

            pluginRegistry.OnRegister(builder.Services);

            builder.Services
                .AddSingleton(jsonOpts)
                .AddSingleton<ILibrary, Library.Library>()
                .AddSingleton<ISongQueue, SongQueue>()
                .AddSingleton<IPlayer, Player>()
                ;

            var host = builder.Build();
            CheckIncorrectAudioPlayers(host.Services);

            pluginRegistry.OnBuilt(host);

            rootCommand.SetAction(_ => host.RunAsync());
            rootCommand.Parse(args).Invoke();
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    private static void CheckIncorrectAudioPlayers(IServiceProvider services)
    {
        // TODO: implement
    }
}
