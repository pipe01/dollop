namespace Dollop.API;

public interface ISongContext
{
    int Count { get; }

    Song Get(int index);
}

public record SongQueueState(int NextPosition, IReadOnlyCollection<Song> Queue);

public interface ISongQueue
{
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
    /// Sets the context and position of the queue.
    /// </summary>
    /// <param name="context">The new context.</param>
    /// <param name="position">The new position.</param>
    void SetContext(ISongContext? context, int position);

    /// <summary>
    /// Advances the queue and returns the next song to play.
    /// </summary>
    /// <param name="wrappedAround">Whether the context wrapped around.</param>
    /// <param name="ignoreQueued">Whether to ignore manually queued songs.</param>
    /// <returns>The next song to play, or null if the queue is empty.</returns>
    Song? Advance(out bool wrappedAround, bool ignoreQueued = false);

    /// <summary>
    /// Rewinds the queue so that a call to <see cref="Advance"/> would return the previous song.
    /// </summary>
    /// <param name="canWrapAround">Whether the queue is allowed to wrap around.</param>
    void Rewind(bool canWrapAround);
}
