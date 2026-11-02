using System;
using Dollop.Core.RPC;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Photino.NET;

namespace Dollop.Core.Services;

public interface IWindowService : IHostedService
{
    void SendMessage(string message);
}

public class WindowService(ILogger<WindowService> Logger, IHostApplicationLifetime AppLifetime, IRouter Router) : IWindowService
{
    private PhotinoWindow? Window;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        new Thread(() =>
        {
            var app = new PhotinoApplication();

            Window = new PhotinoWindow()
                .LoadString("""<html style="background:black"></html>""")
                .SetTitle("My window")
                .SetUseOsDefaultSize(false)
                .SetSize(new(1024, 800))
                .Center()
                .RegisterWebMessageReceivedHandler((_, e) =>
                {
                    Logger.LogTrace("Got message");

                    Task.Run(async () =>
                    {
                        var response = await Router.Handle(e.Message);
                        SendMessage(response);
                    });
                })
                .Load(new Uri("http://localhost:1420"));

            app.Run(Window);
            Window = null;

            AppLifetime.StopApplication();
        }).Start();

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Window?.Close();

        return Task.CompletedTask;
    }

    public void SendMessage(string message)
    {
        if (Window == null)
            throw new InvalidOperationException("Window not initialized");

        Window.Invoke(() => Window.SendWebMessage(message));
    }
}
