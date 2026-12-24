using System.CommandLine;
using System.Runtime.InteropServices;
using System.Text.Json;
using Dollop.API;
using Dollop.API.Finder;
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

        var rootCommand = new RootCommand();
        var logLevelOption = new Option<LogEventLevel>("--log-level")
        {
            DefaultValueFactory = _ => LogEventLevel.Information,
        };
        rootCommand.Add(logLevelOption);

        var earlyParse = rootCommand.Parse(args);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Is(LogEventLevel.Debug)
            .Enrich.FromLogContext()
            .WriteTo.File(
                Path.Combine(DollopPaths.Instance.LogDir, "dollop-.log"), // serilog creates the folder
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7)
            .WriteTo.Console(restrictedToMinimumLevel: earlyParse.GetValue(logLevelOption))
            .CreateLogger();

        Log.Information(
            "Starting Dollop v{Version} ({Configuration}) on {OS} ({Arch}), {Framework}",
            ThisAssembly.Info.InformationalVersion,
            ThisAssembly.Info.Configuration,
            RuntimeInformation.OSDescription,
            RuntimeInformation.OSArchitecture,
            RuntimeInformation.FrameworkDescription
        );
        Log.Debug("Command line: {Arguments}", string.Join(' ', args));

        try
        {
            var pluginRegistry = new PluginRegistry();
            pluginRegistry.AddCommands(rootCommand);

            var jsonOpts = new JsonSerializerOptions(JsonSerializerOptions.Default)
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            var builder = Host.CreateApplicationBuilder(args);
            builder.Services.AddSerilog(Log.Logger);

            builder.Services
                .AddSingleton<IDollopPaths>(DollopPaths.Instance)
                .AddSingleton<IPersistentStore, PersistentStore>()
                .AddSingleton<IPluginRegistry>(pluginRegistry)
                .AddSingleton<ISettingsFile, SettingsFile>()
                .AddSingleton<IMediaCacheManager, MediaCacheManager>()
                .AddSingleton<IAudioDecoder, VorbisDecoderFactory>()
                .AddSingleton<IResourceManager, ResourceManager>()
                .AddSingleton(typeof(IConnectionManager<>), typeof(ConnectionManager<>))
                .AddConnectionScope<ILibraryProvider>(ConnectionScopes.Library)
                .AddConnectionScope<IFinder>(ConnectionScopes.Finder)
                .AddSingleton(typeof(ISettingsSection<>), typeof(SettingsSection<>))
                ;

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

            rootCommand.SetAction(_ =>
            {
                try
                {
                    RunHost(host);
                }
                catch (Exception e)
                {
                    Log.Fatal(e, "Application failed");
                    throw;
                }
            });
            rootCommand.Parse(args).Invoke();
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    private static void RunHost(IHost host)
    {
        var mainLoops = host.Services.GetServices<IMainThreadLoop>().ToArray();

        if (mainLoops.Length > 1)
            throw new InvalidOperationException($"Only one {nameof(IMainThreadLoop)} may be registered, found {mainLoops.Length}");

        if (mainLoops.Length == 0)
        {
            host.Run();
            return;
        }

        using (host)
        {
            var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();

            host.Start();

            try
            {
                mainLoops[0].Run(lifetime.ApplicationStopping);
            }
            finally
            {
                lifetime.StopApplication();
                host.WaitForShutdown();
            }
        }
    }

    private static void CheckIncorrectAudioPlayers(IServiceProvider services)
    {
        // TODO: implement
    }
}
