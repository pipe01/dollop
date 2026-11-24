namespace Dollop.API;

/// <summary>
/// Represents an audio player that can play audio streams and report its playback status and position.
/// Types that implement this interface must also implement <see cref="IStreamAudioPlayer"/>, <see cref="ISampleAudioPlayer"/>, or both.
/// </summary>
public interface IAudioPlayer
{
    /// <summary>
    /// An observable sequence of the player's playback status.
    /// Must be hot.
    /// </summary>
    IObservable<PlaybackStatus> Status { get; }

    /// <summary>
    /// An observable sequence of the player's current position in the audio stream.
    /// It is recommended to throttle this observable to a reasonable frequency, e.g. 5Hz.
    /// Must be hot.
    /// </summary>
    IObservable<TimeSpan> Position { get; }

    /// <summary>
    /// The volume of the player in a linear scale, from 0.0 to 1.0.
    /// </summary>
    float Volume { get; set; }

    /// <summary>
    /// Stops and unloads the currently playing audio stream.
    /// </summary>
    void Stop();

    /// <summary>
    /// Pauses or unpauses the audio stream playback.
    /// </summary>
    /// <param name="paused">If <c>true</c>, the audio will be paused. If <c>false</c>, it will be unpaused.</param>
    void SetPaused(bool paused);

    /// <summary>
    /// Seeks the audio stream to a position relative to the start.
    /// </summary>
    /// <param name="time">The position relative to the start to seek to.</param>
    void Seek(TimeSpan time);
}

public interface IStreamAudioPlayer
{
    AudioFormat[]? SupportedFormats { get; }

    void Load(Stream stream);
}

public interface ISampleAudioPlayer
{
    void Load(ISampleReader decoder);
}
