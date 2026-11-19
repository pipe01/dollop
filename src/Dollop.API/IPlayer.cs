namespace Dollop.API;

public record PlayerState(Song? Song, string? ContextID, PlaybackStatus PlaybackStatus, float Volume, LoopMode LoopMode)
{
    public static readonly PlayerState Empty = new(null, null, PlaybackStatus.Empty, 0, LoopMode.None);
}

public enum LoopMode
{
    None,
    Song,
    All,
}

public interface IPlayer
{
    /// <summary>
    /// The state of the player.
    /// </summary>
    IObservable<PlayerState> State { get; }

    /// <summary>
    /// The position of the player in the currently playing song.
    /// </summary>
    /// <value></value>
    IObservable<TimeSpan> Position { get; }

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
    Task SkipBackwards(CancellationToken cancellationToken = default);

    /// <summary>
    /// Skips to the next song in the queue.
    /// </summary>
    Task SkipForwards(CancellationToken cancellationToken = default);
}
