using System.Runtime.CompilerServices;
using Dollop.API;
using Dollop.Plugins.Interface.Desktop.RPC;
using InfiniFrame;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Interface.Desktop;

class WindowService(ILogger<WindowService> Logger, IHostApplicationLifetime AppLifetime, IRouter Router, IResourceManager ResourceManager, IPlayer Player) : IHostedService, IWindowService
{
    private IInfiniFrameWindow? Window;

    private const string WindowTitle = "Dollop";

    public Task StartAsync(CancellationToken cancellationToken)
    {
        OpenWindow();

        return Task.CompletedTask;
    }

    private bool IsOpen;
    private string? LastPath;

    public event Action<StrongBox<bool>>? Closing;

    private void OpenWindow()
    {
        if (Interlocked.CompareExchange(ref IsOpen, true, false))
            return;

        var thread = new Thread(() =>
        {
            Window = InfiniFrameWindowBuilder.Create()
                .SetBackgroundColor("#000000")
                .SetTitle(WindowTitle)
                .SetSize(1280, 800)
                .SetMinWidth(550)
                .SetMinHeight(400)
                .RegisterWebMessagePostHandler("rpc", (_, message) =>
                {
                    if (message == null)
                        return;

                    Logger.LogTrace("Got message");

                    Task.Run(async () =>
                    {
                        var response = await Router.Handle(message);

                        if (response != null)
                            SendMessage(response);
                    });
                })
                .RegisterNavigationStartingHandler((_, __) =>
                {
                    Router.Reset();
                    return NavigationStartingResult.Allow;
                })
                .EnableStatusBar(false)
                .RegisterCustomSchemeHandler("appres", ResourceSchemeHandler)
                .RegisterWindowClosingHandler((window, _) =>
                {
                    var currentUri = window.GetCurrentUri();
                    LastPath = currentUri?.PathAndQuery;

                    return WindowClosingResult.Close;
                })
                .EnableNotifications(false)
#if RELEASE
                .EnableContextMenu(false)
                .RegisterCustomSchemeHandler("app", AssetSchemeHandler)
                .SetStartPageUrl("app://dollop" + LastPath)
#else
                .SetStartPageUrl("http://localhost:1420" + LastPath)
#endif
                .Build();

            Router.EventMessage += SendMessage;
            using var _ = Player.State.Subscribe(state =>
            {
                if (!state.IsPaused && state.Song is { } song)
                    Window.SetTitle($"{string.Join(", ", song.Artists.Select(a => a.Name))} - {song.Title}");
                else
                    Window.SetTitle(WindowTitle);
            });

            Logger.LogDebug("Waiting for window close");

            Window.WaitForClose();

            Router.EventMessage -= SendMessage;

            Logger.LogDebug("Window has closed, last path: {Path}", LastPath);

            var shouldNotStop = new StrongBox<bool>(false);
            Closing?.Invoke(shouldNotStop);
            if (!shouldNotStop.Value)
            {
                Logger.LogDebug("Stopping application due to window close");
                AppLifetime.StopApplication();
            }

            IsOpen = false;

            Logger.LogDebug("Window thread exited");
        })
        {
            Name = "Window thread",
            IsBackground = true,
        };

        if (OperatingSystem.IsWindows())
            thread.SetApartmentState(ApartmentState.STA);

        Logger.LogDebug("Starting window thread");

        thread.Start();
    }

    private (Stream? Data, string? ContentType) ResourceSchemeHandler(IInfiniFrameWindow window, string url)
    {
        var uri = new Uri(url);

        if (Guid.TryParse(uri.Host, out var id) && ResourceManager.TryRead(id, out var mimeType, out var stream))
            return (stream, mimeType);

        Logger.LogWarning("Requested missing resource {URL}", url);
        return (null, null);
    }

#if RELEASE
    private (Stream? Data, string? ContentType) AssetSchemeHandler(IInfiniFrameWindow window, string url)
    {
        var uri = new Uri(url);
        var stream = Assets.GetStream(uri.AbsolutePath, out var contentType);
        stream ??= Assets.GetStream("/index.html", out contentType);

        return (stream, contentType);
    }
#endif

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (Window != null)
            await Window.CloseAsync(cancellationToken);
    }

    public void SendMessage(string message)
    {
        if (Window == null)
            throw new InvalidOperationException("Window not initialized");

        Window.Invoke(() => Window.SendWebMessage(message));
    }

    public void Activate()
    {
        OpenWindow();
    }
}
