using System.Reactive.Linq;
using System.Reactive.Subjects;
using Dollop.API;
using Microsoft.Extensions.Logging;
using NVorbis;

namespace Dollop.Plugins.Miniaudio;

class MiniaudioPlayer : IAudioPlayer
{
    public AudioFormat[]? SupportedFormats => [new(AudioContainer.OGG, AudioCodec.Vorbis, 48000)];

    public float Volume
    {
        get;
        set
        {
            Current?.Volume = value;
            field = value;
        }
    } = 0.04f;

    public IObservable<TimeSpan> Position => CurrentSubject.Where(s => s != null).SelectMany(s => s!.Position);

    private readonly BehaviorSubject<PlaybackStatus> StatusSubject = new(PlaybackStatus.Stopped);
    public IObservable<PlaybackStatus> Status => StatusSubject;

    private readonly BehaviorSubject<PlayerInstance?> CurrentSubject = new(null);
    private PlayerInstance? Current => CurrentSubject.Value;

    private readonly Lock Lock = new();
    private readonly ILogger<MiniaudioPlayer> Logger;

    public MiniaudioPlayer(ILogger<MiniaudioPlayer> logger)
    {
        Logger = logger;
    }

    public void Play(Stream stream)
    {
        stream.ReadTimeout = 100;

        lock (Lock)
        {
            StatusSubject.OnNext(PlaybackStatus.Loading);

            var reader = new VorbisReader(stream);

            if (Current != null && !Current.IsCompatibleWith(reader))
            {
                Logger.LogDebug("Current player is incompatible with new stream, disposing");

                Current.Dispose();
                CurrentSubject.OnNext(null);
            }

            if (Current == null)
            {
                Logger.LogDebug("Starting new player");

                var instance = new PlayerInstance(reader)
                {
                    Volume = Volume
                };
                CurrentSubject.OnNext(instance);
            }
            else
            {
                Current.ReplaceFile(reader);
            }

            SetPaused(false);
        }
    }

    public void Stop()
    {
        lock (Lock)
        {
            if (Current != null)
            {
                Current.Dispose();
                CurrentSubject.OnNext(null);
                StatusSubject.OnNext(PlaybackStatus.Stopped);
            }
        }
    }

    public void SetPaused(bool paused)
    {
        lock (Lock)
        {
            if (Current != null)
            {
                StatusSubject.OnNext(paused ? PlaybackStatus.Paused : PlaybackStatus.Playing);
                Current.IsPaused = paused;
            }
        }
    }
}
