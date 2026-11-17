using Dollop.Plugins.Interface.Desktop.RPC;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Photino.NET;

namespace Dollop.Plugins.Interface.Desktop;

public interface IWindowService : IHostedService
{
    void SendMessage(string message);
}

public class WindowService(ILogger<WindowService> Logger, IHostApplicationLifetime AppLifetime, IRouter Router) : IWindowService
{
    private readonly PhotinoApplication App = new();
    private PhotinoWindow? Window;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        new Thread(() =>
        {
            Window = new PhotinoWindow()
                .SetTitle("Dollop")
                .SetUseOsDefaultSize(false)
                .SetSize(new(1024, 800))
                .Center()
                .RegisterWebMessageReceivedHandler((_, e) =>
                {
                    Logger.LogTrace("Got message");

                    Task.Run(async () =>
                    {
                        var response = await Router.Handle(e.Message);

                        if (response != null)
                            SendMessage(response);
                    });
                })
                .RegisterInitialContentLoadedHandler((_, _) =>
                {
                    Logger.LogInformation("Initial content loaded");

                    App.MainWindow = Window;
                    Window!.Show();
                })
                .RegisterContentLoadedHandler((_, __) =>
                {
                    Router.Reset();
                })
                .Load(new Uri("http://localhost:1420"));

#if RELEASE
            Window.ContextMenuEnabled = false;
#endif

            App.RegisterStartupHandler((_, _) =>
            {
                Window.Initialize();
            });

            Router.EventMessage += msg => Window.SendWebMessage(msg);

            App.Run();
            Window = null;

            AppLifetime.StopApplication();
        })
        {
            IsBackground = true,
        }.Start();

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Window?.Close();
        App?.Shutdown();

        return Task.CompletedTask;
    }

    public void SendMessage(string message)
    {
        if (Window == null)
            throw new InvalidOperationException("Window not initialized");

        Window.Invoke(() => Window.SendWebMessage(message));
    }
}
