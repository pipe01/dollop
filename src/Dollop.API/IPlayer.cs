namespace Dollop.API;

public record PlayerState(Song? Song, PlaybackStatus PlaybackStatus, float Volume);

public enum LoopMode
{
    None,
    Song,
    All,
}

public interface IPlayer
{
    /// <summary>
    /// The current state of the player.
    /// </summary>
    PlayerState State { get; }

    /// <summary>
    /// Fired when <see cref="State"/> changes.
    /// </summary>
    event Action<PlayerState> StateChanged;

    /// <summary>
    /// The current position of the player in the currently playing song.
    /// </summary>
    /// <value></value>
    float Position { get; }

    /// <summary>
    /// Fired when <see cref="Position"/> changes.
    /// </summary>
    event Action<float> PositionChanged;

    /// <summary>
    /// The current loop mode of the player.
    /// </summary>
    LoopMode LoopMode { get; set; }

    /// <summary>
    /// Fired when <see cref="LoopMode"/> changes.
    /// </summary>
    event Action<LoopMode> LoopModeChanged;

    /// <summary>
    /// Plays a song from a given context and index.
    /// </summary>
    /// <param name="contextID">The ID of the context that contains this song, e.g. a playlist or an album.</param>
    /// <param name="songIndex">Index of the song within the context represented by <paramref name="contextID"/>.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task PlaySong(string contextID, int songIndex, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pauses or unpauses the currently playing audio stream playback.
    /// </summary>
    /// <param name="paused">If <tt>true</tt>, the audio will be paused. If <tt>false</tt>, it will be unpaused.</param>
    void SetPaused(bool paused);

    /// <summary>
    /// Sets the volume of the currently playing audio stream.
    /// </summary>
    /// <param name="volume">The new volume to set from 0.0 to 1.0 in a linear scale.</param>
    void SetVolume(float volume);

    /// <summary>
    /// Seeks the currently playing audio stream to a position relative to the start.
    /// </summary>
    /// <param name="time">The position in seconds relative to the start to seek to.</param>
    void Seek(float time);
}
