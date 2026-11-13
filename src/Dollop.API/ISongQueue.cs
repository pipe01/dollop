namespace Dollop.API;

public interface ISongContext
{
    int Count { get; }

    Song Get(int index);
}

public interface ISongQueue
{
    /// <summary>
    /// The context that the queue is currently playing from, or null if the queue is empty.
    /// </summary>
    ISongContext? Context { get; }

    /// <summary>
    /// Index of the next song to play.
    /// </summary>
    int NextPosition { get; set; }

    /// <summary>
    /// Clears all manually queued songs.
    /// </summary>
    void ClearQueued();

    /// <summary>
    /// Manually adds a song to the end of the queue.
    /// </summary>
    /// <param name="song">The song to add.</param>
    void Enqueue(Song song);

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
    /// <returns>The next song to play, or null if the queue is empty.</returns>
    Song? GetNext(out bool wrappedAround);
}
