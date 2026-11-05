using Dollop.Desktop.RPC;

namespace Dollop.Library;

internal class LibraryController(ILibrary Library) : IController
{
    private readonly TaskCompletionSource RefreshCompletion = new();

    public Task Refresh()
    {
        return Library.Refresh();
    }

    public Album? LookupAlbum(string id) => Library.LookupAlbum(id);
    public Song? LookupSong(string id) => Library.LookupSong(id);
    public Playlist? LookupPlaylist(string id) => Library.LookupPlaylist(id);

    public Task DeletePlaylists(string[] ids) => Library.DeletePlaylists(ids);

    public record PageWithTotal<T>(IEnumerable<T> Page, int Total);
    public PageWithTotal<Album> GetAlbums(int start, int limit) => new(Library.AllAlbums.Skip(start).Take(limit), Library.AllAlbums.Count);
    public PageWithTotal<Song> GetSongs(int start, int limit) => new(Library.AllSongs.Skip(start).Take(limit), Library.AllSongs.Count);
    public PageWithTotal<Playlist> GetPlaylists(int start, int limit) => new(Library.AllPlaylists.Skip(start).Take(limit), Library.AllPlaylists.Count);

    public Task<IReadOnlyList<Song>> GetContainerSongs(string containerID) => Library.GetContainerSongs(containerID);
}
