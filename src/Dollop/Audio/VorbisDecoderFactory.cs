using System.Diagnostics.CodeAnalysis;
using Dollop.API;
using NVorbis;

namespace Dollop.Audio;

class VorbisDecoderFactory : IAudioDecoder
{
    public IReadOnlyCollection<AudioFormat> SupportedFormats { get; } = [new(AudioContainer.OGG, AudioCodec.Vorbis, 48000)];

    public bool TryDecode(Stream stream, [MaybeNullWhen(false)] out ISampleReader decoder)
    {
        VorbisReader reader;
        try
        {
            reader = new VorbisReader(stream, false);
        }
        catch (ArgumentException e) when (e.ParamName == "containerReader")
        {
            decoder = null;
            return false;
        }

        decoder = new Decoder(reader, stream);
        return true;
    }

    private class Decoder(VorbisReader Reader, Stream Stream) : ISampleReader
    {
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

        public void Dispose()
        {
            Reader.Dispose();
            Stream.Dispose();
        }

        public int ReadSamples(Span<float> buffer) => Reader.ReadSamples(buffer);

        public void SeekTo(TimeSpan time) => Reader.SeekTo(time);
    }
}
