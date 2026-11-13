namespace Dollop.API;

public interface IAudioDecoder : IDisposable
{
    int Channels { get; }
    int SampleRate { get; }

    bool IsEndOfStream { get; }
    TimeSpan TimePosition { get; }
    long SamplePosition { get; }
    long BytePosition { get; }

    int ReadTimeout { get; set; }

    int ReadSamples(Span<float> buffer);
    void SeekTo(TimeSpan time);
}
