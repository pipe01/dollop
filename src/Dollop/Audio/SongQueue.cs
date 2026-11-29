using System.Reactive.Subjects;
using Dollop.API;

namespace Dollop.Audio;

public class SongQueue : ISongQueue
{
    public ISongContext? Context { get; private set; }

    private int NextPosition;

    private readonly Lock Lock = new();

    private readonly List<Song> Queue = []; // Last out at index 0, first out at index (Count - 1)

    private readonly BehaviorSubject<SongQueueState> State = new(new(0, []));
    IObservable<SongQueueState> ISongQueue.State => State;

    private void OnUpdate() => State.OnNext(new(NextPosition, [.. Queue]));

    public void ClearQueued()
    {
        lock (Lock)
        {
            Queue.Clear();
            OnUpdate();
        }
    }

    public IReadOnlyCollection<Song> GetQueued()
    {
        lock (Lock)
            return [.. Queue];
    }

    public void Enqueue(Song song)
    {
        lock (Lock)
        {
            Queue.Add(song);
            OnUpdate();
        }
    }

    public void MoveQueued(int fromIndex, int toIndex)
    {
        lock (Lock)
        {
            if (fromIndex < 0 || fromIndex >= Queue.Count)
                throw new ArgumentOutOfRangeException(nameof(fromIndex));
            if (toIndex < 0 || toIndex >= Queue.Count)
                throw new ArgumentOutOfRangeException(nameof(toIndex));

            var song = Queue[fromIndex];
            Queue.RemoveAt(fromIndex);
            Queue.Insert(toIndex, song);

            OnUpdate();
        }
    }

    public void RemoveQueued(int index)
    {
        lock (Lock)
        {
            Queue.RemoveAt(index);
            OnUpdate();
        }
    }

    public async Task<(Song Song, bool WrappedAround)?> Advance(bool ignoreQueued = false, CancellationToken cancellationToken = default)
    {
        bool wrappedAround;
        int pos;

        lock (Lock)
        {
            if (!ignoreQueued && Queue.Count > 0)
            {
                var next = Queue[^1];
                Queue.RemoveAt(Queue.Count - 1);
                OnUpdate();

                return (next, false);
            }

            if (Context == null)
                return null;

            pos = NextPosition;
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
            OnUpdate();
        }

        var song = await Context.Get(pos, cancellationToken);
        return (song, wrappedAround);
    }

    public void SetContext(ISongContext? context, int position)
    {
        lock (Lock)
        {
            ClearQueued();

            Context = context;
            NextPosition = position;

            OnUpdate();
        }
    }

    public void Rewind(bool canWrapAround)
    {
        if (Context == null)
            return;

        lock (Lock)
        {
            int currentPos = NextPosition - 1;

            if (currentPos == 0)
            {
                if (canWrapAround)
                    NextPosition = Context.Count - 1;
                else
                    NextPosition = currentPos;
            }
            else
            {
                NextPosition = currentPos - 1;
            }

            OnUpdate();
        }
    }
}
