namespace Dollop.API;

public interface IAudioPlayer
{
    /// <summary>
    /// List of formats that this player supports. If null it is assumed that it can play any format.
    /// </summary>
    AudioFormat[]? SupportedFormats { get; }

    IObservable<PlaybackStatus> Status { get; }
    IObservable<TimeSpan> Position { get; }

    /// <summary>
    /// The volume of the player in a linear scale, from 0.0 to 1.0.
    /// </summary>
    float Volume { get; set; }

    /// <summary>
    /// Starts decoding an audio stream from a given byte stream, and optionally starts playing it.
    /// </summary>
    /// <param name="stream">The bytes stream to decode.</param>
    /// <param name="startPlaying">Whether to automatically start playing the stream after loading it.</param>
    void Load(Stream stream, bool startPlaying);

    /// <summary>
    /// Stops and unloads the currently playing audio stream.
    /// </summary>
    void Stop();

    /// <summary>
    /// Pauses or unpauses the audio stream playback.
    /// </summary>
    /// <param name="paused">If <tt>true</tt>, the audio will be paused. If <tt>false</tt>, it will be unpaused.</param>
    void SetPaused(bool paused);

    /// <summary>
    /// Seeks the audio stream to a position relative to the start.
    /// </summary>
    /// <param name="time">The position relative to the start to seek to.</param>
    void Seek(TimeSpan time);
}
