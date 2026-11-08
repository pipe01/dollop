using Dollop.API;

namespace Dollop.Audio;

public class SongQueue : ISongQueue
{
    public ISongContext? Context { get; private set; }
    public int NextPosition { get; set; }

    private readonly Lock ContextLock = new();

    private readonly Queue<Song> Queue = new();

    public void ClearQueued()
    {
        Queue.Clear();
    }

    public void Enqueue(Song song)
    {
        Queue.Enqueue(song);
    }

    public Song? GetNext(out bool wrappedAround)
    {
        if (Queue.TryDequeue(out var next))
        {
            wrappedAround = false;
            return next;
        }

        lock (ContextLock)
        {
            if (Context == null)
            {
                wrappedAround = false;
                return null;
            }

            int pos = NextPosition;
            if (NextPosition >= Context.Count)
            {
                wrappedAround = true;
                pos = 0;
            }
            else
            {
                wrappedAround = false;
            }
            NextPosition = pos + 1;

            return Context.Get(pos);
        }
    }

    public void SetContext(ISongContext? context, int position)
    {
        lock (ContextLock)
        {
            Context = context;
            NextPosition = position;
        }
    }
}
