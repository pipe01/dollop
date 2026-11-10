using Dollop.API;
using NVorbis;

namespace Dollop.Plugins.Miniaudio;

class VorbisAudioDecoder(VorbisReader Reader, Stream Stream) : IAudioDecoder
{
    public int Channels => Reader.Channels;

    public int SampleRate => Reader.SampleRate;

    public bool IsEndOfStream => Reader.IsEndOfStream;

    public TimeSpan TimePosition => Reader.TimePosition;

    public int ReadTimeout { get => Stream.ReadTimeout; set => Stream.ReadTimeout = value; }

    public void Dispose() => Reader.Dispose();

    public int ReadSamples(Span<float> buffer) => Reader.ReadSamples(buffer);

    public void SeekTo(TimeSpan time) => Reader.SeekTo(time);
}
