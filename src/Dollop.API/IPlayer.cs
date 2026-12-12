namespace Dollop.API;

/// <summary>
/// Represents the current state of the player, excluding the playback position, which is represented separately in <see cref="IPlayer.Position"/>.
/// </summary>
/// <param name="Song">The currently playing song, or null if none is loaded.</param>
/// <param name="ContextID">The context that is currently active, e.g. an album or a playlist.</param>
/// <param name="IsPaused">Indicates if the player is currently paused.</param>
/// <param name="Volume">The current volume, from 0.0 to 1.0 in a linear scale.</param>
/// <param name="LoopMode">The current loop mode.</param>
public record PlayerState(Song? Song, string? ContextID, bool IsPaused, float Volume, LoopMode LoopMode)
{
    /// <summary>
    /// An empty player state, representing a player that is not playing anything.
    /// </summary>
    public static readonly PlayerState Empty = new(null, null, true, 0, LoopMode.None);
}

/// <summary>
/// Represents a loop mode for the player.
/// </summary>
public enum LoopMode
{
    /// <summary>
    /// No looping, the player will stop when it reaches the end of the context.
    /// </summary>
    None,

    /// <summary>
    /// Loop the current song, the player will restart the song when it reaches the end.
    /// </summary>
    Song,

    /// <summary>
    /// Loop the current context, the player will restart the context when it reaches the end.
    /// </summary>
    All,
}

/// <summary>
/// Represents a player capable of playing songs from a context in a music library.
/// </summary>
/// <remarks>This interface is not meant to be implemented by plugins.</remarks>
public interface IPlayer
{
    /// <summary>
    /// The state of the player.
    /// </summary>
    IObservable<PlayerState> State { get; }

    /// <summary>
    /// The position of the player in the currently playing song.
    /// </summary>
    IObservable<TimeSpan> Position { get; }

    /// <summary>
    /// Raised when the player has seeked to a new position in the currently playing song.
    /// </summary>
    /// <remarks>
    /// This event is not fired during normal playback progress, only when the user or the application has explicitly seeked to a new position.
    /// </remarks>
    event Action<TimeSpan> Seeked;

    /// <summary>
    /// Plays a song from a given context and index.
    /// </summary>
    /// <param name="contextID">The ID of the context that contains this song, e.g. a playlist or an album.</param>
    /// <param name="songIndex">Index of the song within the context represented by <paramref name="contextID"/>.</param>
    /// <param name="startPlaying">If true, the song will be unpaused after loading the song.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task PlaySong(string contextID, int songIndex, bool startPlaying = true, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pauses or unpauses the currently playing audio stream playback.
    /// </summary>
    /// <param name="paused">If <c>true</c>, the audio will be paused. If <c>false</c>, it will be unpaused.</param>
    void SetPaused(bool paused);

    /// <summary>
    /// Sets the volume of the currently playing audio stream.
    /// </summary>
    /// <param name="volume">The new volume to set from 0.0 to 1.0 in a linear scale.</param>
    void SetVolume(float volume);

    /// <summary>
    /// Sets the loop mode of the player.
    /// </summary>
    /// <param name="loopMode">The new loop mode to set.</param>
    void SetLoopMode(LoopMode loopMode);

    /// <summary>
    /// Seeks the currently playing audio stream to a position relative to the start.
    /// </summary>
    /// <param name="time">The position relative to the start to seek to.</param>
    void Seek(TimeSpan time);

    /// <summary>
    /// Skips to the previous song in the queue or restarts the current song if it has been playing for some time.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task SkipBackwards(CancellationToken cancellationToken = default);

    /// <summary>
    /// Skips to the next song in the queue.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task SkipForwards(CancellationToken cancellationToken = default);
}
