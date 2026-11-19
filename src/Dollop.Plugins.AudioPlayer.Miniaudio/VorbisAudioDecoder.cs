using Dollop.API;
using NVorbis;

namespace Dollop.Plugins.AudioPlayer.Miniaudio;

class VorbisAudioDecoder(Stream Stream) : IAudioDecoder
{
    private readonly VorbisReader Reader = new(Stream);

    public int Channels => Reader.Channels;
    public int SampleRate => Reader.SampleRate;

    public bool IsEndOfStream => Reader.IsEndOfStream;
    public TimeSpan TimePosition => Reader.TimePosition;
    public long BytePosition => Stream.Position;
    public long SamplePosition => Reader.SamplePosition;

    public int ReadTimeout
    {
        get => Stream.CanTimeout ? Stream.ReadTimeout : 0;
        set
        {
            if (Stream.CanTimeout)
                Stream.ReadTimeout = value;
        }
    }

    public void Dispose() => Reader.Dispose();

    public int ReadSamples(Span<float> buffer) => Reader.ReadSamples(buffer);

    public void SeekTo(TimeSpan time) => Reader.SeekTo(time);
}
