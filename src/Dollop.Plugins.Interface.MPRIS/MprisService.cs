using Microsoft.Extensions.Hosting;
using Tmds.DBus.Protocol;
using Dollop.API;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Interface.MPRIS;

class MprisService(IPlayer Player, ILibrary Library, ILogger<MprisService> Logger) : IHostedService
{
    private readonly DBusConnection Connection = new(DBusAddress.Session!);

    private MprisHandler? Handler;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await Connection.ConnectAsync();

        Handler = new(Connection, Player, Library);
        Connection.AddMethodHandler(Handler);

        string nameSuffix;
        if (Environment.GetEnvironmentVariable("MPRIS_SUFFIX") is { } suffix)
            nameSuffix = suffix;
        else
            nameSuffix = $"Dollop.instance.{Environment.ProcessId}";

        string name = "org.mpris.MediaPlayer2." + nameSuffix;
        Logger.LogDebug("Requesting DBus name {Name}", name);

        await Connection.RequestNameAsync(name);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Connection.Dispose();

        return Task.CompletedTask;
    }
}
