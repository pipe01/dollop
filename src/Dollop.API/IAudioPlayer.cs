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
    /// An event that is raised when the player encounters an error while reading the audio stream.
    /// </summary>
    event Action<Exception> ReadErrored;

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

/// <summary>
/// Represents an audio player that can play encoded audio streams directly, without them being decoded beforehand.
/// </summary>
public interface IStreamAudioPlayer
{
    /// <summary>
    /// The audio formats that this player can play in order of preference, or <c>null</c> if it accepts any format.
    /// </summary>
    AudioFormat[]? SupportedFormats { get; }

    /// <summary>
    /// Loads an encoded audio stream, replacing the currently loaded one if there is any.
    /// The player takes ownership of the stream and must close it once it's no longer needed.
    /// </summary>
    /// <param name="stream">The encoded audio stream to load.</param>
    void Load(Stream stream);
}

/// <summary>
/// Represents an audio player that can play already decoded audio samples.
/// </summary>
public interface ISampleAudioPlayer
{
    /// <summary>
    /// Loads a source of audio samples, replacing the currently loaded one if there is any.
    /// The player takes ownership of the reader and must dispose it once it's no longer needed.
    /// </summary>
    /// <param name="decoder">The reader from which to get the audio samples.</param>
    void Load(ISampleReader decoder);
}
