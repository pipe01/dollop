using System.Runtime.CompilerServices;
using Dollop.API;
using Dollop.Plugins.Interface.Desktop.RPC;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Photino.NET;

namespace Dollop.Plugins.Interface.Desktop;

class WindowService(ILogger<WindowService> Logger, IHostApplicationLifetime AppLifetime, IRouter Router, IResourceManager ResourceManager, IPlayer Player) : IMainThreadLoop, IWindowService
{
    private const string WindowTitle = "Dollop";

    private readonly PhotinoApplication App = new()
    {
        ShutdownMode = PhotinoShutdownMode.OnExplicitShutdown,
    };

    private PhotinoWindow? Window;
    private IDisposable? TitleSubscription;
    private string? LastPath;

    public event Action<StrongBox<bool>>? Closing;

    public void Run(CancellationToken stoppingToken)
    {
        CancellationTokenRegistration stoppingRegistration = default;

        App.DispatcherUnhandledException += (_, e) => Logger.LogError(e.ExceptionObject as Exception, "Unhandled exception on window thread");

        App.RegisterStartupHandler((_, _) =>
        {
            stoppingRegistration = stoppingToken.Register(() => App.Dispatcher.BeginInvoke(() =>
            {
                Logger.LogDebug("Shutting down window loop");
                App.Shutdown(force: true);
            }));
        });

        try
        {
            Logger.LogDebug("Starting window loop");
            var exitCode = App.Run(CreateWindow());

            if (exitCode != 0)
                Logger.LogError("Window loop exited with code {ExitCode}", exitCode);
        }
        finally
        {
            Logger.LogDebug("Window loop exited");
            stoppingRegistration.Dispose();
        }
    }

    private PhotinoWindow CreateWindow()
    {
        var window = new PhotinoWindow { LogVerbosity = 0 }
            .SetTitle(WindowTitle)
            .SetSize(1280, 800)
            .Center()
            .SetMinWidth(550)
            .SetMinHeight(400)
            .SetStatusBarEnabled(false)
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
            .RegisterNavigationStartingHandler((_, _) => Router.Reset())
            .RegisterCustomSchemeHandler("appres", ResourceSchemeHandler)
            .RegisterClosingHandler((sender, _) =>
            {
                var currentUrl = ((PhotinoWindow)sender!).CurrentUrl;
                LastPath = currentUrl != null ? new Uri(currentUrl).PathAndQuery : null;
            })
            .RegisterClosedHandler((_, _) => OnWindowClosed())
#if RELEASE
            .SetContextMenuEnabled(false)
            .RegisterCustomSchemeHandler("app", AssetSchemeHandler)
            .Load("app://dollop" + LastPath);
#else
            .Load("http://localhost:1420" + LastPath);
#endif

        Window = window;

        Router.EventMessage += SendMessage;
        TitleSubscription = Player.State.Subscribe(state =>
        {
            var title = !state.IsPaused && state.Song is { } song
                ? $"{string.Join(", ", song.Artists.Select(a => a.Name))} - {song.Title}"
                : WindowTitle;

            App.Dispatcher.BeginInvoke(() =>
            {
                if (Window == window && !window.IsClosed)
                    window.SetTitle(title);
            });
        });

        return window;
    }

    private void OnWindowClosed()
    {
        Router.EventMessage -= SendMessage;
        TitleSubscription?.Dispose();
        TitleSubscription = null;
        Window = null;

        Logger.LogDebug("Window has closed, last path: {Path}", LastPath);

        if (AppLifetime.ApplicationStopping.IsCancellationRequested)
            return;

        var shouldNotStop = new StrongBox<bool>(false);
        Closing?.Invoke(shouldNotStop);
        if (!shouldNotStop.Value)
        {
            Logger.LogDebug("Stopping application due to window close");
            AppLifetime.StopApplication();
        }
    }

    private Stream? ResourceSchemeHandler(PhotinoWindow window, string scheme, string url, out string? contentType)
    {
        var uri = new Uri(url);

        if (Guid.TryParse(uri.Host, out var id) && ResourceManager.TryRead(id, out var mimeType, out var stream))
        {
            contentType = mimeType;
            return stream;
        }

        Logger.LogWarning("Requested missing resource {URL}", url);
        contentType = null;
        return null;
    }

#if RELEASE
    private Stream? AssetSchemeHandler(PhotinoWindow window, string scheme, string url, out string? contentType)
    {
        var uri = new Uri(url);
        var stream = Assets.GetStream(uri.AbsolutePath, out contentType);
        stream ??= Assets.GetStream("/index.html", out contentType);

        return stream;
    }
#endif

    public void SendMessage(string message)
    {
        App.Dispatcher.BeginInvoke(() =>
        {
            if (Window is { IsInitialized: true, IsClosed: false } window)
                window.SendWebMessage(message);
        });
    }

    public void Activate()
    {
        App.Dispatcher.BeginInvoke(() =>
        {
            if (Window is { IsInitialized: true, IsClosed: false } window)
                window.Activate();
            else
                CreateWindow().Show();
        });
    }
}
