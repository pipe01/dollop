using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;
using Dollop.API;
using H.NotifyIcon.Core;
using H.NotifyIcon.Interop;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Interface.Windows;

record WindowsSettings(bool ShowTray) : ISettingsObject
{
    public WindowsSettings() : this(true) { }

    public static string SectionName => "Windows";
}

class TrayService(IPlayer Player, IWindowService? Window, IHostApplicationLifetime AppLifetime, ISettingsSection<WindowsSettings> Settings, ILogger<TrayService> Logger) : IHostedService
{
    private const string Tooltip =
#if DEBUG
        "Dollop (debug)";
#else
        "Dollop";
#endif

    private TrayIcon? Tray;
    private Icon? Icon;
    private IDisposable? Subscription;
    private volatile PlayerState State = PlayerState.Empty;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!Settings.Current.ShowTray)
            return;

        Subscription = Player.State.Subscribe(s => State = s);

        // TrayIconWithContextMenu can run the message loop itself, but an exception while creating the icon would then
        // be thrown on its thread and crash the app, so run the loop here instead
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var thread = new Thread(() =>
        {
            try
            {
                using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("tray-icon")!;
                Icon = new Icon(stream, IconUtilities.GetRequiredCustomIconSize(largeIcon: false));

                Tray = new TrayIcon
                {
                    Icon = Icon.Handle,
                    ToolTip = Tooltip,
                };
                Tray.MessageWindow.MouseEventReceived += OnMouseEvent;
                Tray.MessageWindow.TaskbarCreated += OnTaskbarCreated;
                Tray.Create();
            }
            catch (Exception e)
            {
                started.SetException(e);
                return;
            }

            started.SetResult();

            WindowUtilities.RunMessageLoop();
        })
        {
            IsBackground = true,
            Name = "Tray icon thread",
        };
        thread.Start();

        try
        {
            await started.Task;
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Failed to create tray icon");
            Tray = null;
            return;
        }

        Window?.Closing += OnWindowClosing;
    }

    private void OnMouseEvent(object? sender, MessageWindow.MouseEventReceivedEventArgs args)
    {
        try
        {
            switch (args.MouseEvent)
            {
                case MouseEvent.IconLeftMouseUp:
                    Window?.Activate();
                    break;

                case MouseEvent.IconRightMouseUp:
                    ShowMenu(args.Point);
                    break;
            }
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Failed to handle tray icon click");
        }
    }

    private void OnTaskbarCreated(object? sender, EventArgs args)
    {
        try
        {
            Logger.LogDebug("Taskbar was recreated, adding tray icon again");

            Tray?.TryRemove();
            Tray?.Create();
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Failed to add tray icon again after taskbar restart");
        }
    }

    private void ShowMenu(Point point)
    {
        if (Tray == null)
            return;

        var state = State;
        var hasSong = state.Song != null;

        var menu = new PopupMenu();

        if (Window != null)
        {
            menu.Items.Add(Item("Show Dollop", Window.Activate));
            menu.Items.Add(new PopupMenuSeparator());
        }

        menu.Items.Add(Item(state.IsPaused ? "Play" : "Pause", () => Player.SetPaused(!state.IsPaused), hasSong));
        menu.Items.Add(Item("Previous", () => RunAsync(Player.SkipBackwards), hasSong));
        menu.Items.Add(Item("Next", () => RunAsync(Player.SkipForwards), hasSong));
        menu.Items.Add(new PopupMenuSeparator());
        menu.Items.Add(Item("Quit", AppLifetime.StopApplication));

        // Close when clicking outside of it
        WindowUtilities.SetForegroundWindow(Tray.WindowHandle);
        menu.Show(Tray.WindowHandle, point.X, point.Y);

        PopupMenuItem Item(string text, Action onClick, bool enabled = true)
        {
            return new(text, (_, _) =>
            {
                try
                {
                    onClick();
                }
                catch (Exception e)
                {
                    Logger.LogError(e, "Tray menu action {Item} failed", text);
                }
            })
            {
                Enabled = enabled,
            };
        }

        void RunAsync(Func<CancellationToken, Task> action)
        {
            Task.Run(async () =>
            {
                try
                {
                    await action(CancellationToken.None);
                }
                catch (Exception e)
                {
                    Logger.LogError(e, "Tray menu action failed");
                }
            });
        }
    }

    private void OnWindowClosing(StrongBox<bool> shouldNotStop)
    {
        if (Tray != null)
            shouldNotStop.Value = true;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Window?.Closing -= OnWindowClosing;
        Subscription?.Dispose();

        Tray?.Dispose();
        Icon?.Dispose();

        return Task.CompletedTask;
    }
}
