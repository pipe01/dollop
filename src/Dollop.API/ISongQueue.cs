namespace Dollop.API;

public interface ISongContext
{
    int Count { get; }

    Song Get(int index);
}

public interface ISongQueue
{
    ISongContext? Context { get; }

    /// <summary>
    /// Index of the next song to play.
    /// </summary>
    int NextPosition { get; set; }

    void ClearQueued();
    void Enqueue(Song song);

    void SetContext(ISongContext? context, int position);
    Song? GetNext(out bool wrappedAround);
}
