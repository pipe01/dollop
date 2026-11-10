namespace Dollop.API;

public interface IAudioDecoder : IDisposable
{
    int Channels { get; }
    int SampleRate { get; }

    bool IsEndOfStream { get; }
    TimeSpan TimePosition { get; }

    int ReadTimeout { get; set; }

    int ReadSamples(Span<float> buffer);
    void SeekTo(TimeSpan time);
}
