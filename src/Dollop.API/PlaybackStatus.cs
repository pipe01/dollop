namespace Dollop.API;

/// <summary>
/// Represents the current playback status of the player.
/// </summary>
public enum PlaybackStatus
{
    /// <summary>
    /// The player currently has no loaded song.
    /// </summary>
    Empty,

    /// <summary>
    /// The player is downloading a song but not enough data has been received to start playback yet.
    /// </summary>
    Preloading,

    /// <summary>
    /// The player has loaded an audio stream and it is currently playing.
    /// </summary>
    Playing,

    /// <summary>
    /// The player has loaded an audio stream and it is currently paused.
    /// </summary>
    Paused,

    /// <summary>
    /// The player has loaded an audio stream and it is currently seeking to a position in the audio stream.
    /// </summary>
    Seeking,
}
