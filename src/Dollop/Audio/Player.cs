using System.Diagnostics.CodeAnalysis;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Dollop.API;
using Dollop.Utils;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dollop.Audio;

public class Player : IPlayer
{
    private record PersistedState(string? ContextId, string? SongId, LoopMode LoopMode, float Volume);

    private static readonly Guid PersistentKey = Guid.Parse("83e8a73b-c8c6-4a2f-bced-ed22cab83aa0");

    private readonly IAudioPlayer AudioPlayer;
    private readonly ILibrary Library;
    private readonly ILogger Logger;
    private readonly ISongQueue SongQueue;
    private readonly IMediaCacheManager MediaCacheManager;
    private readonly IEnumerable<IAudioDecoder> AudioDecoders;
    private readonly IPersistentStore PersistentStore;

    private readonly BehaviorSubject<PlayerState> State = new(PlayerState.Empty);
    IObservable<PlayerState> IPlayer.State => State;

    private readonly BehaviorSubject<TimeSpan> Position = new(TimeSpan.Zero);
    IObservable<TimeSpan> IPlayer.Position => Position;

    public event Action<TimeSpan>? Seeked;

    public Player(
        IAudioPlayer audioPlayer,
        ILibrary library,
        ILogger<Player> logger,
        ISongQueue songQueue,
        IHostApplicationLifetime lifetime,
        IMediaCacheManager cacheManager,
        IEnumerable<IAudioDecoder> audioDecoders,
        IPersistentStore persistentStore
    )
    {
        AudioPlayer = audioPlayer;
        Library = library;
        Logger = logger;
        SongQueue = songQueue;
        MediaCacheManager = cacheManager;
        AudioDecoders = audioDecoders;
        PersistentStore = persistentStore;

        lifetime.ApplicationStopping.Register(() => AudioPlayer.Stop());

        audioPlayer.ReadErrored += OnReadErrored;

        UpdateState(s => s with { Volume = AudioPlayer.Volume });

        AudioPlayer.Position.Subscribe(Position.OnNext);

        // Status changing from Playing to Ended means that the audio file has ended, play next one
        AudioPlayer.Status
            .Zip(AudioPlayer.Status.Skip(1))
            .Do(p => Logger.LogDebug("Player state transition: {From} to {To}", p.First, p.Second))
            .Where(v => v.First == PlaybackStatus.Playing && v.Second == PlaybackStatus.Empty)
            .ObserveOn(TaskPoolScheduler.Default)
            .Select(_ => Observable.FromAsync(async ct =>
            {
                try
                {
                    await PlayNextSong(canLoopSong: true, ignoreQueued: false, ct);
                }
                catch (Exception e)
                {
                    Logger.LogError(e, "Error while trying to play next song");
                }
            }))
            .Switch()
            .Subscribe();

        State.Subscribe(state => PersistentStore.Write(PersistentKey, new PersistedState(state.ContextID, state.Song?.Id, state.LoopMode, state.Volume)));
    }

    private void OnReadErrored(Exception exception)
    {
        // TODO: report error somehow
    }

    private readonly Lock StateLock = new();
    private void UpdateState(Func<PlayerState, PlayerState> updater)
    {
        lock (StateLock)
            State.OnNext(updater(State.Value));
    }

    private readonly Utils.AsyncLock PlaySongLock = new();
    public async Task PlaySong(string contextID, int songIndex, CancellationToken cancellationToken = default)
    {
        using var _ = await PlaySongLock.TakeAsync(cancellationToken);

        AudioPlayer.SetPaused(true);
        UpdateState(s => s with { ContextID = contextID, IsPaused = false });

        Logger.LogDebug("Playing context {ContextID} at index {SongIndex}", contextID, songIndex);

        if (SongQueue.Context is not LibraryContainerContext containerContext || containerContext.ContainerId != contextID)
            containerContext = await LibraryContainerContext.Create(contextID, Library, songIndex, cancellationToken);

        SongQueue.SetContext(containerContext, songIndex);

        await PlayNextSong(canLoopSong: false, ignoreQueued: false, cancellationToken);
    }

    private CancellationTokenSource? CurrentPlayCancellation;
    private readonly SemaphoreSlim PlayLock = new(1, 1);
    private async Task PlayNextSong(bool canLoopSong, bool ignoreQueued, CancellationToken cancellationToken = default)
    {
        AudioPlayer.SetPaused(true);

        Logger.LogDebug("Getting next song from queue");

        var newCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var prevCts = Interlocked.Exchange(ref CurrentPlayCancellation, newCts);

        try
        {
            prevCts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // We may call Cancel() if CurrentPlayCancellation is swapped to the new CTS
            // before it is set to null below and after it's disposed
        }

        bool acquired = false;
        try
        {
            await PlayLock.WaitAsync(newCts.Token);
            acquired = true;

            await PlayNextInner(newCts.Token);
        }
        catch (OperationCanceledException)
        {
            Logger.LogDebug("Cancelled song load");
        }
        finally
        {
            Interlocked.CompareExchange(ref CurrentPlayCancellation, null, newCts);
            newCts.Dispose();

            if (acquired)
                PlayLock.Release();
        }

        async Task PlayNextInner(CancellationToken cancellationToken)
        {
            Song? next;
            bool wrapped;

            if (canLoopSong && State.Value.LoopMode == LoopMode.Song && State.Value.Song != null)
            {
                next = State.Value.Song;
                wrapped = false;
            }
            else
            {
                var result = await SongQueue.Advance(ignoreQueued, cancellationToken);
                if (result == null)
                {
                    next = null;
                    wrapped = false;
                }
                else
                {
                    next = result.Value.Song;
                    wrapped = result.Value.WrappedAround;
                }
            }

            if (next == null)
            {
                UpdateState(s => s with { Song = null, IsPaused = true });

                Logger.LogDebug("Queue is empty");
                AudioPlayer.Stop();
                return;
            }

            // TODO: optimization: seek to start if we would load the same song

            bool shouldPlay = !wrapped || State.Value.LoopMode == LoopMode.All;
            UpdateState(s => s with { Song = next, IsPaused = !shouldPlay });

            Logger.LogDebug("Got song {SongID} from queue, requesting audio stream", next.Id);

            if (!await TryLoadSong(next, false, cancellationToken))
                throw new InvalidOperationException($"Failed to load song {next.Id}");

            SetPaused(!shouldPlay);
        }
    }

    // See docs/audio-loading.mmd for a flowchart of this method.
    private async Task<bool> TryLoadSong(Song song, bool secondPass, CancellationToken cancellationToken)
    {
        var disableCache = Environment.GetEnvironmentVariable("NO_CACHE") == "1";
        if (disableCache)
            Logger.LogInformation("Cache is disabled");

        if (!disableCache && MediaCacheManager.TryFindExisting(song, out var cachedPath, out var cachedFormat))
        {
            if (AudioPlayer is IStreamAudioPlayer streamPlayer)
            {
                if (streamPlayer.SupportedFormats == null || streamPlayer.SupportedFormats.Contains(cachedFormat))
                {
                    LoadOrCancelStream(streamPlayer, OpenCached());
                    return true;
                }
                else if (TryLoadSampled())
                {
                    return true;
                }
                else
                {
                    return await TryDeleteCacheAndRetry();
                }
            }
            else if (TryLoadSampled())
            {
                return true;
            }
            else
            {
                return await TryDeleteCacheAndRetry();
            }

            FileStream OpenCached() => File.Open(cachedPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            void DeleteCached() => File.Delete(cachedPath);

            bool TryLoadSampled()
            {
                if (AudioPlayer is ISampleAudioPlayer samplePlayer)
                {
                    if (TryFindDecoder(cachedFormat, OpenCached(), out var reader))
                    {
                        LoadOrCancelSample(samplePlayer, reader);
                        return true;
                    }
                    else
                    {
                        return false;
                    }
                }

                return false;
            }

            async Task<bool> TryDeleteCacheAndRetry()
            {
                if (secondPass)
                    return false;

                DeleteCached();
                return await TryLoadSong(song, true, cancellationToken);
            }
        }
        else
        {
            if (AudioPlayer is IStreamAudioPlayer streamPlayer)
            {
                var audioStream = await FetchAudioStream(streamPlayer.SupportedFormats);

                LoadOrCancelStream(streamPlayer, audioStream.DataStream);
                return true;
            }
            else if (AudioPlayer is ISampleAudioPlayer samplePlayer)
            {
                var availableFormats = AudioDecoders.SelectMany(d => d.SupportedFormats).ToArray();
                var stream = await FetchAudioStream(availableFormats);

                if (TryFindDecoder(stream.Format, stream.DataStream, out var reader))
                {
                    LoadOrCancelSample(samplePlayer, reader);
                    return true;
                }
                else
                {
                    stream.DataStream.Dispose();
                    return false;
                }
            }
            else
            {
                return false;
            }
        }

        async Task<AudioStream> FetchAudioStream(AudioFormat[]? formats)
        {
            var download = await Library.Provider!.GetAudioStream(song.Id, formats, cancellationToken);
            var cachedFile = MediaCacheManager.GetPathFor(song, download.Format);
            var cachedStream = FileCachedStream.Create(download.DataStream, cachedFile);

            return new(cachedStream, download.Format);
        }

        bool TryFindDecoder(AudioFormat format, Stream stream, [MaybeNullWhen(false)] out ISampleReader reader)
        {
            foreach (var possible in AudioDecoders)
            {
                if (possible.SupportedFormats.Contains(format))
                {
                    stream.Seek(0, SeekOrigin.Begin);

                    try
                    {
                        if (possible.TryDecode(stream, out reader))
                        {
                            reader = new RingBufferSampleReader(reader);
                            return true;
                        }
                    }
                    catch (Exception e)
                    {
                        Logger.LogWarning(e, "Decoder {DecoderType} threw an exception while trying to decode format {Format}", possible.GetType().Name, format);
                    }
                }
            }

            stream.Dispose();
            reader = null;
            return false;
        }

        void LoadOrCancelSample(ISampleAudioPlayer player, ISampleReader reader)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                reader.Dispose();
                throw new OperationCanceledException(cancellationToken);
            }

            player.Load(reader);
        }
        void LoadOrCancelStream(IStreamAudioPlayer player, Stream stream)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                stream.Dispose();
                throw new OperationCanceledException(cancellationToken);
            }

            player.Load(stream);
        }
    }

    public void SetPaused(bool paused)
    {
        AudioPlayer.SetPaused(paused);

        UpdateState(s => s with { IsPaused = paused });
    }
    public void SetVolume(float volume)
    {
        AudioPlayer.Volume = volume;

        UpdateState(s => s with { Volume = volume });
    }
    public void SetLoopMode(LoopMode loopMode) => UpdateState(s => s with { LoopMode = loopMode });

    public void Seek(TimeSpan time)
    {
        Position.OnNext(time);
        AudioPlayer.Seek(time);

        Seeked?.Invoke(time);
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
