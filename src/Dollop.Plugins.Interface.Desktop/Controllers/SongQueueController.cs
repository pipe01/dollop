using Dollop.API;
using Dollop.Plugins.Interface.Desktop.RPC;

namespace Dollop.Plugins.Interface.Desktop.Controllers;

class SongQueueController(ISongQueue SongQueue, ILibrary Library) : IController
{
    public IObservable<SongQueueState> State => SongQueue.State;

    public async Task Enqueue(string songID, CancellationToken cancellationToken = default)
    {
        var song = await Library.LookupSong(songID, cancellationToken) ?? throw new ArgumentException($"Song with ID {songID} not found");

        SongQueue.Enqueue(song);
    }

    public void ClearQueued() => SongQueue.ClearQueued();
    public IReadOnlyCollection<Song> GetQueued() => SongQueue.GetQueued();
    public void MoveQueued(int fromIndex, int toIndex) => SongQueue.MoveQueued(fromIndex, toIndex);
    public void RemoveQueued(int index) => SongQueue.RemoveQueued(index);

    public IReadOnlyCollection<Song>? GetContextSongs(int start, int limit)
    {
        if (SongQueue.Context == null)
            return null;

        var songs = new List<Song>(limit);
        for (int i = start; i < start + limit && i < SongQueue.Context.Count; i++)
        {
            songs.Add(SongQueue.Context.Get(i));
        }
        return songs;
    }
}
