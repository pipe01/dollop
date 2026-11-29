namespace Dollop.API;

/// <summary>
/// Represents a context in which a song can be found in, e.g. an album or a playlist.
/// </summary>
public interface ISongContext
{
    /// <summary>
    /// Gets the number of songs in this context.
    /// </summary>
    int Count { get; }

    /// <summary>
    /// Gets the song at the given index in this context.
    /// </summary>
    /// <param name="index">The index of the song to get.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if the index is out of range.</exception>
    Task<Song> Get(int index, CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents the state of a song queue.
/// </summary>
/// <param name="NextPosition">The position of the next song to play.</param>
/// <param name="Queue">The list of manually queued songs.</param>
public record SongQueueState(int NextPosition, IReadOnlyCollection<Song> Queue);

/// <summary>
/// Represents a succession of songs that are read from an <see cref="ISongContext"/> or from a manual queue of songs.
/// The queue has priority over the context when the next song is requested, and the context is only used when the queue is empty.
/// </summary>
public interface ISongQueue
{
    /// <summary>
    /// Gets the current state of the song queue.
    /// </summary>
    IObservable<SongQueueState> State { get; }

    /// <summary>
    /// The context that the queue is currently playing from, or null if the queue is empty.
    /// </summary>
    ISongContext? Context { get; }

    /// <summary>
    /// Clears all manually queued songs.
    /// </summary>
    void ClearQueued();

    /// <summary>
    /// Gets a read-only collection of all manually queued songs.
    /// </summary>
    IReadOnlyCollection<Song> GetQueued();

    /// <summary>
    /// Manually adds a song to the end of the queue.
    /// </summary>
    /// <param name="song">The song to add.</param>
    void Enqueue(Song song);

    /// <summary>
    /// Moves a song in the queue from one index to another.
    /// </summary>
    /// <param name="fromIndex">The index of the song to move.</param>
    /// <param name="toIndex">The index to move the song to.</param>
    void MoveQueued(int fromIndex, int toIndex);

    /// <summary>
    /// Removes a song from the queue.
    /// </summary>
    /// <param name="index">The index of the song to remove.</param>
    void RemoveQueued(int index);

    /// <summary>
    /// Sets the context and position of the queue. Also clears the manually queued songs.
    /// </summary>
    /// <param name="context">The new context.</param>
    /// <param name="position">The new position.</param>
    void SetContext(ISongContext? context, int position);

    /// <summary>
    /// Advances the queue and returns the next song to play.
    /// If the queue is not empty and <paramref name="ignoreQueued"/> is <c>false</c>, a song is dequeued and returned.
    /// Otherwise, the song in the context at <see cref="SongQueueState.NextPosition"/> is returned and advanced.
    /// </summary>
    /// <param name="ignoreQueued">Whether to ignore manually queued songs.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The next song to play, or null if there are no more songs to play. The second item in the tuple indicates whether the context wrapped around to the beginning.</returns>
    Task<(Song Song, bool WrappedAround)?> Advance(bool ignoreQueued = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Rewinds the context so that a call to <see cref="Advance"/> would return the previous song (ignoring the manual queue).
    /// </summary>
    /// <param name="canWrapAround">Whether the queue is allowed to wrap around.</param>
    void Rewind(bool canWrapAround);
}
