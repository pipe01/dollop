using System.Reactive.Linq;
using System.Reactive.Subjects;
using Dollop.API;
using Microsoft.Extensions.Logging;

namespace Dollop.Audio;

public class Player : IPlayer
{
    private readonly IAudioPlayer AudioPlayer;
    private readonly ILibrary Library;
    private readonly ILogger Logger;
    private readonly ISongQueue SongQueue;

    private readonly BehaviorSubject<PlayerState> State = new(new(null, null, PlaybackStatus.Empty, 0, LoopMode.None));
    IObservable<PlayerState> IPlayer.State => State;

    private readonly BehaviorSubject<TimeSpan> Position = new(TimeSpan.Zero);
    IObservable<TimeSpan> IPlayer.Position => Position;

    public Player(IAudioPlayer audioPlayer, ILibrary library, ILogger<Player> logger, ISongQueue songQueue)
    {
        AudioPlayer = audioPlayer;
        Library = library;
        Logger = logger;
        SongQueue = songQueue;

        State.OnNext(State.Value with { Volume = AudioPlayer.Volume });

        // Only report position when the status changes, otherwise we can just extrapolate it
        AudioPlayer.Status
            .WithLatestFrom(AudioPlayer.Position)
            .DistinctUntilChanged(p => p.First)
            .Select(p => p.Second)
            .Do(p => Logger.LogInformation("Position changed {}", p))
            .Subscribe(Position.OnNext);

        AudioPlayer.Status
            .DistinctUntilChanged()
            .Subscribe(s => State.OnNext(State.Value with { PlaybackStatus = s }));

        // Status changing from Playing to Ended means that the audio file has ended, play next one
        AudioPlayer.Status
            .Zip(AudioPlayer.Status.Skip(1))
            .Do(p => Logger.LogDebug("Player state transition: {} to {}", p.First, p.Second))
            .Where(v => v.First == PlaybackStatus.Playing && v.Second == PlaybackStatus.Empty)
            .Select(_ => Observable.FromAsync(ct => PlayNextSong(canLoopSong: true, ignoreQueued: false, ct)))
            .Switch()
            .Subscribe();
        // .Subscribe(next =>
        // {
        //     Position.OnNext(TimeSpan.Zero);

        //     if (next == null)
        //         AudioPlayer.Stop();
        //     else
        //         AudioPlayer.Load(next.Value.Stream, next.Value.ShouldPlay);
        // });
    }

    private CancellationTokenSource? CurrentPlayCancellation;
    public async Task PlaySong(string contextID, int songIndex, CancellationToken cancellationToken = default)
    {
        using var newCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var prevCts = Interlocked.Exchange(ref CurrentPlayCancellation, newCts);
        prevCts?.Cancel();

        try
        {
            AudioPlayer.SetPaused(true);
            State.OnNext(State.Value with { ContextID = contextID });

            Logger.LogDebug("Playing context {} at index {}", contextID, songIndex);

            var items = await Library.GetContainerSongs(contextID, newCts.Token);
            var context = new ListContext(items);

            SongQueue.ClearQueued();
            SongQueue.SetContext(context, songIndex);

            await PlayNextSong(canLoopSong: false, ignoreQueued: false, newCts.Token);
        }
        catch (TaskCanceledException)
        {
            Logger.LogDebug("Cancelled song {} load", songIndex);
        }
        finally
        {
            Interlocked.CompareExchange(ref CurrentPlayCancellation, null, newCts);
        }
    }

    private async Task PlayNextSong(bool canLoopSong, bool ignoreQueued, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting next song from queue");

        bool wrapped = false;
        var next = canLoopSong && State.Value.LoopMode == LoopMode.Song && State.Value.Song != null
            ? State.Value.Song
            : SongQueue.Advance(out wrapped, ignoreQueued);

        State.OnNext(State.Value with { Song = next, PlaybackStatus = PlaybackStatus.Preloading });

        if (next == null)
        {
            Logger.LogDebug("Queue is empty");
            AudioPlayer.Stop();
            return;
        }

        Logger.LogDebug("Got song {} from queue, requesting audio stream", next.LibraryID);

        var stream = await Library.Provider!.GetAudioStream(next.LibraryID, AudioPlayer.SupportedFormats, cancellationToken);
        var buffered = new BufferingStream(stream);

        Logger.LogDebug("Got audio stream, loading into player");

        AudioPlayer.Load(buffered, startPlaying: !wrapped || State.Value.LoopMode == LoopMode.All);
    }

    public void SetPaused(bool paused) => AudioPlayer.SetPaused(paused);
    public void SetVolume(float volume)
    {
        AudioPlayer.Volume = volume;

        State.OnNext(State.Value with { Volume = volume });
    }
    public void SetLoopMode(LoopMode loopMode) => State.OnNext(State.Value with { LoopMode = loopMode });

    public void Seek(TimeSpan time)
    {
        Position.OnNext(time);
        AudioPlayer.Seek(time);
    }

    public async Task SkipBackwards(CancellationToken cancellationToken = default)
    {
        if (State.Value.LoopMode == LoopMode.Song || Position.Value > TimeSpan.FromSeconds(3))
        {
            Seek(TimeSpan.Zero);
        }
        else
        {
            SongQueue.Rewind(canWrapAround: State.Value.LoopMode == LoopMode.All);

            // Ignore manually queued items so that we instead go backwards in the context
            await PlayNextSong(canLoopSong: true, ignoreQueued: true, cancellationToken);
        }
    }

    public async Task SkipForwards(CancellationToken cancellationToken = default)
    {
        await PlayNextSong(canLoopSong: true, ignoreQueued: false, cancellationToken);
    }
}
