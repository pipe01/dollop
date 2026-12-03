using System.Reactive.Linq;
using Dollop.API;
using Jellyfin.Sdk;
using Jellyfin.Sdk.Generated.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Library.Jellyfin;

class JellyfinInterface(IPlayer Player, ILibrary Library, ILogger<JellyfinInterface> Logger) : IHostedService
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
                    (var a, var b) => a.Id == b.Id ? (false, true, false) : (true, false, true),
                };

                try
                {
                    if (send_stop)
                        await client.Sessions.Playing.Stopped.PostAsync(new() { ItemId = Guid.Parse(oldState.Song!.Id) }, cancellationToken: ct);

                    if (send_start)
                    {
                        await client.Sessions.Playing.PostAsync(new() { ItemId = Guid.Parse(newState.Song!.Id) }, cancellationToken: ct);
                        await MarkContainersPlayed(client, newState, ct);
                    }

                    if (send_progress)
                    {
                        await client.Sessions.Playing.Progress.PostAsync(new()
                        {
                            ItemId = Guid.Parse(newState.Song!.Id),
                            PositionTicks = (long?)(position.TotalMicroseconds * 10),
                            IsPaused = newState.IsPaused,
                            IsMuted = newState.Volume < 0.001,
                        }, cancellationToken: ct);
                    }
                }
                catch (TaskCanceledException) { }
                catch (Exception e)
                {
                    Logger.LogWarning(e, "Failed to send playback status to Jellyfin");
                }
            }))
            .Switch()
            .Subscribe();

        return Task.CompletedTask;
    }

    /// <summary>
    /// Jellyfin only tracks the last played date for the song itself, not for the album, playlist or artist
    /// it was played from. Set it explicitly on those so the "Recents" sidebar sort works.
    /// </summary>
    private async Task MarkContainersPlayed(JellyfinApiClient client, PlayerState state, CancellationToken ct)
    {
        var ids = new HashSet<Guid>();

        if (Guid.TryParse(state.ContextID, out var contextId))
            ids.Add(contextId);

        foreach (var artist in state.Song!.Artists)
        {
            if (Guid.TryParse(artist.Id, out var artistId))
                ids.Add(artistId);
        }

        var now = DateTimeOffset.UtcNow;

        foreach (var id in ids)
        {
            try
            {
                await client.UserItems[id].UserData.PostAsync(new UpdateUserItemDataDto { LastPlayedDate = now }, cancellationToken: ct);
            }
            catch (Exception e) when (e is not TaskCanceledException)
            {
                Logger.LogWarning(e, "Failed to update last played date for item {ItemId}", id);
            }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (Library.Provider is JellyfinLibraryProvider provider)
            await provider.Client.Sessions.Playing.Stopped.PostAsync(new(), cancellationToken: cancellationToken);

        Subscription?.Dispose();
    }
}
