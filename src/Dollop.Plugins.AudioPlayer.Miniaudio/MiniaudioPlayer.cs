using System.Reactive.Linq;
using System.Reactive.Subjects;
using Dollop.API;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.AudioPlayer.Miniaudio;

class MiniaudioPlayer(ILogger<MiniaudioPlayer> Logger) : IAudioPlayer, ISampleAudioPlayer
{
    public AudioFormat[]? SupportedFormats => [new(AudioContainer.OGG, AudioCodec.Vorbis, 48000)];

    public float Volume
    {
        get;
        set
        {
            Instance?.Volume = value;
            field = value;
        }
    } = 0.5f;

    public IObservable<TimeSpan> Position => InstanceSubject.Where(s => s != null).SelectMany(s => s!.Position);

    private readonly BehaviorSubject<PlaybackStatus> StatusSubject = new(PlaybackStatus.Empty);
    public IObservable<PlaybackStatus> Status => StatusSubject;

    private readonly BehaviorSubject<PlayerInstance?> InstanceSubject = new(null);
    private PlayerInstance? Instance => InstanceSubject.Value;

    public event Action<Exception>? ReadErrored;

    private readonly Lock Lock = new();

    public void Load(ISampleReader reader)
    {
        lock (Lock)
        {
            StatusSubject.OnNext(PlaybackStatus.Preloading);

            if (Instance != null && !Instance.IsCompatibleWith(reader))
            {
                Logger.LogDebug("Current player is incompatible with new stream, disposing");

                Instance.Dispose();
                InstanceSubject.OnNext(null);
            }

            if (Instance == null)
            {
                Logger.LogDebug("Starting new player");

                var instance = new PlayerInstance(reader)
                {
                    Volume = Volume,
                };
                instance.ReadErrored += OnReadErrored;
                instance.SongEnded += OnSongEnded;
                InstanceSubject.OnNext(instance);
            }
            else
            {
                Instance.ReplaceFile(reader);
            }

            StatusSubject.OnNext(PlaybackStatus.Paused);
        }
    }

    private void OnReadErrored(Exception exception)
    {
        ThreadPool.QueueUserWorkItem(_ => ReadErrored?.Invoke(exception));
    }

    private void OnSongEnded()
    {
        ThreadPool.QueueUserWorkItem(_ => StatusSubject.OnNext(PlaybackStatus.Empty));
    }

    public void Stop()
    {
        lock (Lock)
        {
            if (Instance != null)
            {
                Instance.Dispose();
                InstanceSubject.OnNext(null);
                StatusSubject.OnNext(PlaybackStatus.Empty);
            }
        }
    }

    public void SetPaused(bool paused)
    {
        lock (Lock)
        {
            if (Instance != null)
            {
                StatusSubject.OnNext(paused ? PlaybackStatus.Paused : PlaybackStatus.Playing);
                Instance.IsPaused = paused;
            }
        }
    }

    public void Seek(TimeSpan time)
    {
        lock (Lock)
        {
            var previousStatus = StatusSubject.Value;
            StatusSubject.OnNext(PlaybackStatus.Seeking);
            Instance?.Seek(time);
            StatusSubject.OnNext(previousStatus);
        }
    }
}
