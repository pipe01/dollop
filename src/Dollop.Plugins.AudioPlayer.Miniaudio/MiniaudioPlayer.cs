using System.Reactive.Linq;
using System.Reactive.Subjects;
using Dollop.API;
using Microsoft.Extensions.Logging;
using NVorbis;

namespace Dollop.Plugins.AudioPlayer.Miniaudio;

class MiniaudioPlayer : IAudioPlayer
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
    } = 0.1f;

    public IObservable<TimeSpan> Position => InstanceSubject.Where(s => s != null).SelectMany(s => s!.Position);

    private readonly BehaviorSubject<PlaybackStatus> StatusSubject = new(PlaybackStatus.Empty);
    public IObservable<PlaybackStatus> Status => StatusSubject;

    private readonly BehaviorSubject<PlayerInstance?> InstanceSubject = new(null);
    private PlayerInstance? Instance => InstanceSubject.Value;

    private readonly Lock Lock = new();
    private readonly ILogger<MiniaudioPlayer> Logger;

    public MiniaudioPlayer(ILogger<MiniaudioPlayer> logger)
    {
        Logger = logger;
    }

    public void Load(Stream stream, bool startPlaying)
    {
        lock (Lock)
        {
            StatusSubject.OnNext(PlaybackStatus.Preloading);

            var decoder = new VorbisAudioDecoder(stream);

            if (Instance != null && !Instance.IsCompatibleWith(decoder))
            {
                Logger.LogDebug("Current player is incompatible with new stream, disposing");

                Instance.Dispose();
                InstanceSubject.OnNext(null);
            }

            if (Instance == null)
            {
                Logger.LogDebug("Starting new player");

                var instance = new PlayerInstance(decoder)
                {
                    Volume = Volume
                };
                instance.SongEnded += () => StatusSubject.OnNext(PlaybackStatus.Empty);
                InstanceSubject.OnNext(instance);
            }
            else
            {
                Instance.ReplaceFile(decoder);
            }

            SetPaused(!startPlaying);
        }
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
