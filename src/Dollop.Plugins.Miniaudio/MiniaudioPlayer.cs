using Dollop.API;
using Microsoft.Extensions.Logging;
using NVorbis;

namespace Dollop.Plugins.Miniaudio;

class MiniaudioPlayer(ILogger<MiniaudioPlayer> Logger) : IPlayer
{
    public AudioFormat[]? SupportedFormats => [new(AudioContainer.OGG, AudioCodec.Vorbis, 48000)];

    public bool IsPaused
    {
        get => Current?.IsPaused ?? true;
        set => Current?.IsPaused = value;
    }

    public float Volume
    {
        get;
        set
        {
            Current?.Volume = value;
            field = value;
        }
    } = 0.1f;

    public TimeSpan Position
    {
        get => Current?.Position ?? TimeSpan.Zero;
        set => Current?.Position = value;
    }

    private PlayerInstance? Current;

    public void Play(Stream stream)
    {
        var reader = new VorbisReader(stream);

        if (Current != null && !Current.IsCompatibleWith(reader))
        {
            Logger.LogDebug("Current player is incompatible with new stream, disposing");

            Current.Dispose();
            Current = null;
        }

        if (Current == null)
        {
            Logger.LogDebug("Starting new player");

            Current = new(reader)
            {
                Volume = Volume
            };
            Current.Start();
        }
        else
        {
            lock (Current.File)
            {
                Current.File.Dispose();
            }
            Current.File = reader;
        }

        IsPaused = false;
    }
}
