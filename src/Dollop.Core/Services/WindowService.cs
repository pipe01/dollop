using System;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Photino.NET;

namespace Dollop.Core.Services;

public class WindowService : IHostedService
{
    private readonly ILogger Logger;
    private readonly IHostApplicationLifetime AppLifetime;

    private PhotinoWindow? Window;

    public WindowService(ILogger<WindowService> logger, IHostApplicationLifetime lifetime)
    {
        Logger = logger;
        AppLifetime = lifetime;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        new Thread(() =>
        {
            Window = new PhotinoWindow()
                .LoadRawString("""<html style="background:black"></html>""")
                .SetTitle("My window")
                .SetUseOsDefaultSize(false)
                .SetSize(new(1024, 800))
                .Center()
                // .SetContextMenuEnabled(false)
                .Load(new Uri("http://localhost:1420"));

            Window.WaitForClose();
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
}
