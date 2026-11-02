using System.Net;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;
using Dollop.Core.Catalog;
using Dollop.Core.Desktop;
using Dollop.Core.Desktop.RPC;
using Dollop.Core.Desktop.RPC.Controllers;
using Jellyfin.Sdk;
using Jellyfin.Sdk.WebSockets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Authentication;

namespace Dollop.Core;

public static class Program
{
    static void Main(string[] args)
    {
        var jsonOpts = new JsonSerializerOptions(JsonSerializerOptions.Default)
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var builder = Host.CreateApplicationBuilder(args);

        builder.Services.AddSingleton<IWindowService, WindowService>()
            .AddHostedService(sp => sp.GetRequiredService<IWindowService>())
            .AddSingleton(jsonOpts)
            .AddSingleton<IRouter, Router>()
            .AddSingleton<IController, JellyfinController>()
            ;

        AddJellyfinServices(builder.Services);

        var host = builder.Build();

        if (args.Contains("--generate-ts"))
        {
            var generator = new TypeScriptGenerator(jsonOpts);
            foreach (var controller in host.Services.GetRequiredService<IRouter>().GetControllers())
            {
                generator.Generate(controller.Value);
            }
            generator.GenerateObject(typeof(Request));
            generator.GenerateObject(typeof(Response));
            Console.WriteLine(generator.ToString());
            return;
        }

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
