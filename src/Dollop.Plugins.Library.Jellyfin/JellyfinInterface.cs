using System.Reactive.Linq;
using Dollop.API;
using Microsoft.Extensions.Hosting;

namespace Dollop.Plugins.Library.Jellyfin;

class JellyfinInterface(IPlayer Player, ILibrary Library) : IHostedService
{
    private IDisposable? Subscription;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var state = Player.State.Throttle(TimeSpan.FromMilliseconds(500));

        Subscription = state
            .Zip(state.Skip(1))
            .Select(tuple =>
                // If no state change for some time, emit same state for progress report "keep-alive"
                Observable
                    .Return(tuple)
                    .Concat(
                        Observable
                            .Interval(TimeSpan.FromSeconds(5))
                            .Select(_ => (tuple.First, tuple.First))
                    )
            )
            .Switch()
            .WithLatestFrom(Player.Position)
            .Select(tuple => Observable.FromAsync(async ct =>
            {
                if (Library.Provider is not JellyfinLibraryProvider provider)
                    return;

                var client = provider.Client;

                var ((oldState, newState), position) = tuple;

                var (send_stop, send_progress, send_start) = (oldState.Song, newState.Song) switch
                {
                    (null, null) => (false, false, false),
                    (null, _) => (false, false, true),
                    (_, null) => (true, false, false),
                    (var a, var b) => a.LibraryID == b.LibraryID ? (false, true, false) : (true, false, true),
                };

                if (send_stop)
                    await client.Sessions.Playing.Stopped.PostAsync(new() { ItemId = Guid.Parse(oldState.Song!.LibraryID) }, cancellationToken: ct);

                if (send_start)
                    await client.Sessions.Playing.PostAsync(new() { ItemId = Guid.Parse(newState.Song!.LibraryID) }, cancellationToken: ct);

                if (send_progress)
                {
                    await client.Sessions.Playing.Progress.PostAsync(new()
                    {
                        ItemId = Guid.Parse(newState.Song!.LibraryID),
                        PositionTicks = (long?)(position.TotalMicroseconds * 10),
                        IsPaused = newState.PlaybackStatus != PlaybackStatus.Playing,
                        IsMuted = newState.Volume < 0.001,
                    }, cancellationToken: ct);
                }
            }))
            .Switch()
            .Subscribe();

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Subscription?.Dispose();

        return Task.CompletedTask;
    }
}
