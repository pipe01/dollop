using System.CommandLine;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using Dollop.Core.Desktop;
using Dollop.Core.Desktop.RPC;
using Dollop.Core.Jellyfin;
using Dollop.Core.Library;
using Jellyfin.Sdk;
using Jellyfin.Sdk.WebSockets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Authentication;

namespace Dollop.Core;

public static class Program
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

        var rootCommand = new RootCommand("Sample app for System.CommandLine");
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

        builder.Services
            .AddSingleton<IWindowService, WindowService>()
            .AddHostedService(sp => sp.GetRequiredService<IWindowService>())
            .AddSingleton(jsonOpts)
            .AddSingleton<IRouter, Router>()
            .AddSingleton<ILibrary, Library.Library>()
            .AddSingleton<IController, JellyfinController>()
            .AddSingleton<IController, LibraryController>()
            ;

        AddJellyfinServices(builder.Services);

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

        host.Services.GetRequiredService<JellyfinSdkSettings>().Initialize(
            "Dollop",
            "0.1.0",
            Environment.MachineName,
            Environment.MachineName
        );

        host.Run();
    }

    private static void AddJellyfinServices(IServiceCollection services)
    {
        services.AddHttpClient("Default", c =>
        {
            c.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Dollop", "0.1.0"));

            c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(MediaTypeNames.Application.Json, 1.0));
            c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*", 0.8));
        })
        .ConfigurePrimaryHttpMessageHandler(_ => new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            RequestHeaderEncodingSelector = (_, _) => Encoding.UTF8
        });

        services.AddSingleton<JellyfinSdkSettings>();
        services.AddSingleton<IAuthenticationProvider, JellyfinAuthenticationProvider>();
        services.AddScoped<IRequestAdapter, JellyfinRequestAdapter>(s => new JellyfinRequestAdapter(
            s.GetRequiredService<IAuthenticationProvider>(),
            s.GetRequiredService<JellyfinSdkSettings>(),
            s.GetRequiredService<IHttpClientFactory>().CreateClient("Default")));
        services.AddScoped<JellyfinApiClient>();
        services.AddSingleton<JellyfinWebSocketClient>();
    }
}
