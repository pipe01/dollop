using Microsoft.Extensions.Hosting;
using Tmds.DBus.Protocol;
using Dollop.API;

namespace Dollop.Plugins.Interface.MPRIS;

class MprisService(IPlayer Player, ILibrary Library) : IHostedService
{
    private readonly DBusConnection Connection = new(DBusAddress.Session!);

    private MprisHandler? Handler;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await Connection.ConnectAsync();

        Handler = new(Connection, Player, Library);
        Connection.AddMethodHandler(Handler);

        await Connection.RequestNameAsync("org.mpris.MediaPlayer2.Dollop.instance" + Environment.ProcessId);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Connection.Dispose();

        return Task.CompletedTask;
    }
}
