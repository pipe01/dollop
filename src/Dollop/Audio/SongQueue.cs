using Dollop.API;

namespace Dollop.Audio;

public class SongQueue : ISongQueue
{
    public ISongContext? Context { get; private set; }
    public int NextPosition { get; set; }

    private readonly Lock Lock = new();

    private readonly Queue<Song> Queue = new();

    public void ClearQueued()
    {
        lock (Lock)
            Queue.Clear();
    }

    public void Enqueue(Song song)
    {
        lock (Lock)
            Queue.Enqueue(song);
    }

    public Song? GetNext(out bool wrappedAround)
    {
        lock (Lock)
        {
            if (Queue.TryDequeue(out var next))
            {
                wrappedAround = false;
                return next;
            }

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
        lock (Lock)
        {
            Context = context;
            NextPosition = position;
        }
    }
}
