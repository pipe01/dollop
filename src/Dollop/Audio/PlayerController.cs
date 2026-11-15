using System.Reactive.Linq;
using System.Reactive.Subjects;
using Dollop.API;
using Dollop.Desktop.RPC;
using Dollop.Library;
using Microsoft.Extensions.Logging;

namespace Dollop.Audio;

public class PlayerController : IPlayer, IController
{
    private readonly IAudioPlayer AudioPlayer;
    private readonly ILibrary Library;
    private readonly ILogger Logger;
    private readonly ISongQueue SongQueue;

    private readonly BehaviorSubject<PlayerState> StateSubject = new(new(null, PlaybackStatus.Empty, 0));
    public PlayerState State => StateSubject.Value;
    public event Action<PlayerState>? StateChanged;

    private readonly BehaviorSubject<TimeSpan> PositionSubject = new(TimeSpan.Zero);
    public float Position => (float)PositionSubject.Value.TotalSeconds;

    public LoopMode LoopMode
    {
        get;
        set
        {
            field = value;
            LoopModeChanged?.Invoke(value);
        }
    } = LoopMode.None;

    public event Action<float>? PositionChanged;
    public event Action<LoopMode>? LoopModeChanged;

    public PlayerController(IAudioPlayer audioPlayer, ILibrary library, ILogger<PlayerController> logger, ISongQueue songQueue)
    {
        AudioPlayer = audioPlayer;
        Library = library;
        Logger = logger;
        SongQueue = songQueue;

        StateSubject.Subscribe(s => StateChanged?.Invoke(s));
        StateSubject.OnNext(State with { Volume = AudioPlayer.Volume });

        PositionSubject.Subscribe(p => PositionChanged?.Invoke((float)p.TotalSeconds));

        // Only report position when the status changes, otherwise we can just extrapolate it
        AudioPlayer.Status
            .WithLatestFrom(AudioPlayer.Position)
            .DistinctUntilChanged(p => p.First)
            .Select(p => p.Second)
            .Do(p => Logger.LogInformation("Position changed {}", p))
            .Subscribe(PositionSubject.OnNext);

        AudioPlayer.Status
            .DistinctUntilChanged()
            .Subscribe(s => StateSubject.OnNext(State with { PlaybackStatus = s }));

        // Status changing from Playing to Ended means that the audio file has ended, play next one
        AudioPlayer.Status
            .Zip(AudioPlayer.Status.Skip(1))
            .Do(p => Logger.LogDebug("Player state transition: {} to {}", p.First, p.Second))
            .Where(v => v.First == PlaybackStatus.Playing && v.Second == PlaybackStatus.Empty)
            .Select(_ => Observable.FromAsync(ct => GetNextStream(ct)))
            .Switch()
            .Subscribe(next =>
            {
                if (LoopMode == LoopMode.Song)
                {
                    Seek(0);
                }
                else
                {
                    PositionSubject.OnNext(TimeSpan.Zero);

                    if (next == null)
                        AudioPlayer.Stop();
                    else
                        AudioPlayer.Load(next.Value.Stream, next.Value.ShouldPlay);
                }
            });
    }

    private async Task<(Stream Stream, bool ShouldPlay)?> GetNextStream(CancellationToken cancellationToken)
    {
        Logger.LogDebug("Getting next song from queue");

        var next = SongQueue.GetNext(out var wrapped); // TODO: pause if wrapped and not looping

        StateSubject.OnNext(State with { Song = next });

        if (next == null)
        {
            Logger.LogDebug("Queue is empty");
            return null;
        }

        Logger.LogDebug("Got song {} from queue", next.LibraryID);

        var stream = await Library.Provider!.GetAudioStream(next.LibraryID, AudioPlayer.SupportedFormats, cancellationToken);
        var buffered = new BufferingStream(stream);

        Logger.LogDebug("Got audio stream");

        return (buffered, !wrapped || LoopMode == LoopMode.All);
    }

    private CancellationTokenSource? CurrentPlayCancellation;
    public async Task PlaySong(string contextID, int songIndex, CancellationToken cancellationToken = default)
    {
        using var newCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var prevCts = Interlocked.Exchange(ref CurrentPlayCancellation, newCts);
        prevCts?.Cancel();

        AudioPlayer.SetPaused(true);

        try
        {
            Logger.LogDebug("Playing context {} at index {}", contextID, songIndex);

            var items = await Library.GetContainerSongs(contextID, newCts.Token);
            var context = new ListContext(items);

            SongQueue.SetContext(context, songIndex);

            var next = await GetNextStream(newCts.Token);
            if (next != null)
                AudioPlayer.Load(next.Value.Stream, true);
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

    public void SetPaused(bool paused) => AudioPlayer.SetPaused(paused);
    public void SetVolume(float volume)
    {
        AudioPlayer.Volume = volume;

        StateSubject.OnNext(State with { Volume = volume });
    }

    public void Seek(float time)
    {
        var timeSpan = TimeSpan.FromSeconds(time);

        PositionSubject.OnNext(timeSpan);
        AudioPlayer.Seek(timeSpan);
    }
}
