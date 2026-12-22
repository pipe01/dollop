using Microsoft.Extensions.Hosting;
using Tmds.DBus.Protocol;
using Dollop.API;
using Microsoft.Extensions.Logging;
using Generated.DBus;
using Dollop.API.Utils;
using System.Runtime.CompilerServices;

namespace Dollop.Plugins.Interface.Linux;

record LinuxSettings(bool ShowTray, bool EnableMpris) : ISettingsObject
{
    public LinuxSettings() : this(true, true) { }

    public static string SectionName => "Linux";
}

class LinuxService(IPlayer Player, ILibrary Library, ILogger<LinuxService> Logger, IWindowService? Window, IHostApplicationLifetime AppLifetime, ISettingsSection<LinuxSettings> Settings) : IHostedService
{
    private readonly DBusConnection Connection = new(DBusAddress.Session!);

    private MprisHandler? MprisHandler;
    private StatusNotifierItemHandler? NotifierItemHandler;
    private DBusMenuHandler? MenuHandler;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await Connection.ConnectAsync();

        await ApplySettings(Settings.Current);

        Window?.Closing += OnWindowClosing;
    }

    private readonly AsyncLock ApplySettingsLock = new();
    private async Task ApplySettings(LinuxSettings settings)
    {
        using var _ = await ApplySettingsLock.TakeAsync();

        try
        {
            if (settings.EnableMpris && MprisHandler == null)
            {
                Logger.LogDebug("Enabling MPRIS handler");

                MprisHandler = new(Connection, Player, Library);

                Connection.AddMethodHandler(MprisHandler);

                Logger.LogDebug("Requesting DBus name {Name}", MprisHandler.Name);
                await Connection.RequestNameAsync(MprisHandler.Name);
            }
            else if (!settings.EnableMpris && MprisHandler != null)
            {
                Logger.LogDebug("Disabling MPRIS handler");

                MprisHandler.Dispose();
                MprisHandler = null;
            }
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Failed to apply MPRIS settings");
        }

        try
        {
            // TODO: Handle partial failures where one is null and the other isn't

            if (settings.ShowTray && NotifierItemHandler == null && MenuHandler == null)
            {
                NotifierItemHandler = new(Connection, Window);
                MenuHandler = new(Connection, Player, Window, AppLifetime);

                Connection.AddMethodHandler(NotifierItemHandler);
                Connection.AddMethodHandler(MenuHandler);

                Logger.LogDebug("Requesting DBus name {Name}", NotifierItemHandler.Name);
                await Connection.RequestNameAsync(NotifierItemHandler.Name);

                var watcher = new StatusNotifierWatcher(Connection, "org.kde.StatusNotifierWatcher", "/StatusNotifierWatcher");
                await watcher.RegisterStatusNotifierItemAsync(NotifierItemHandler.Name);
            }
            else if (!settings.ShowTray && NotifierItemHandler != null && MenuHandler != null)
            {
                await Connection.ReleaseNameAsync(NotifierItemHandler.Name);

                Connection.RemoveMethodHandler(MenuHandler.Path);
                Connection.RemoveMethodHandler(NotifierItemHandler.Path);

                MenuHandler.Dispose();
                MenuHandler = null;
                NotifierItemHandler = null;
            }
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Failed to apply tray icon settings");
        }
    }

    private void OnWindowClosing(StrongBox<bool> shouldNotStop)
    {
        if (Settings.Current.ShowTray)
            shouldNotStop.Value = true;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Connection.Dispose();

        return Task.CompletedTask;
    }
}
