using System.Net;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;
using Dollop.Core.RPC;
using Dollop.Core.Services;
using Jellyfin.Sdk;
using Jellyfin.Sdk.WebSockets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Authentication;

public static class Program
{
    static void Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        builder.Services.AddSingleton<IWindowService, WindowService>();
        builder.Services.AddHostedService(sp => sp.GetRequiredService<IWindowService>());

        builder.Services.AddSingleton<IRouter, Router>();

        AddJellyfinServices(builder.Services);

        var host = builder.Build();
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
