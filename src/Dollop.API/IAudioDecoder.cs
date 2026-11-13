namespace Dollop.API;

/// <summary>
/// Represents a source of audio waveforms in f32 format that can seek.
/// </summary>
public interface IAudioDecoder : IDisposable
{
    /// <summary>
    /// Number of channels that the underlying audio stream contains.
    /// </summary>
    int Channels { get; }

    /// <summary>
    /// Sample rate in Hz of the underlying audio stream.
    /// </summary>
    int SampleRate { get; }

    /// <summary>
    /// Whether the underlying audio stream has reached the end.
    /// </summary>
    bool IsEndOfStream { get; }

    /// <summary>
    /// The current position in the audio stream represented as a time duration.
    /// </summary>
    TimeSpan TimePosition { get; }

    /// <summary>
    /// The current position in the audio stream in samples.
    /// </summary>
    long SamplePosition { get; }

    /// <summary>
    /// The current position in the audio stream in bytes.
    /// </summary>
    long BytePosition { get; }

    /// <summary>
    /// If greater than zero, represents a number of milliseconds after which calls to <see cref="ReadSamples"/> and
    /// <see cref="SeekTo"/> will throw a <see cref="TimeoutException"/>.
    /// </summary>
    int ReadTimeout { get; set; }

    /// <summary>
    /// Reads enough samples from the underlying audio stream to fill <paramref name="buffer"/>.
    /// The samples will be interleaved as in PCM, e.g. Left, Right, Left, Right, Left, Right.
    /// </summary>
    /// <param name="buffer">The buffer into which to put audio samples.</param>
    /// <returns>The number of samples read.</returns>
    int ReadSamples(Span<float> buffer);

    /// <summary>
    /// Seeks the underlying audio stream to a position relative to the start.
    /// </summary>
    /// <param name="time">The position relative to the start to seek to.</param>
    void SeekTo(TimeSpan time);
}
