using Microsoft.Extensions.Hosting;
using Tmds.DBus.Protocol;
using Dollop.API;
using Microsoft.Extensions.Logging;
using Generated.DBus;

namespace Dollop.Plugins.Interface.Linux;

class LinuxService(IPlayer Player, ILibrary Library, ILogger<LinuxService> Logger, IWindowService? Window) : IHostedService
{
    private readonly DBusConnection Connection = new(DBusAddress.Session!);

    private MprisHandler? MprisHandler;
    private StatusNotifierItemHandler? NotifierItemHandler;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await Connection.ConnectAsync();

        MprisHandler = new(Connection, Player, Library);
        NotifierItemHandler = new(Connection, Window);

        Connection.AddMethodHandler(MprisHandler);
        Connection.AddMethodHandler(NotifierItemHandler);

        Logger.LogDebug("Requesting DBus name {Name}", MprisHandler.Name);
        await Connection.RequestNameAsync(MprisHandler.Name);

        Logger.LogDebug("Requesting DBus name {Name}", NotifierItemHandler.Name);
        await Connection.RequestNameAsync(NotifierItemHandler.Name);

        var watcher = new StatusNotifierWatcher(Connection, "org.kde.StatusNotifierWatcher", "/StatusNotifierWatcher");
        await watcher.RegisterStatusNotifierItemAsync(NotifierItemHandler.Name);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Connection.Dispose();

        return Task.CompletedTask;
    }
}
