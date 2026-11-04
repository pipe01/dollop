using Dollop.Desktop.RPC;

namespace Dollop.Library;

internal class LibraryController(ILibrary Library) : IController
{
    public Task Refresh() => Library.Refresh();

    public Album? LookupAlbum(string id) => Library.LookupAlbum(id);
    public Song? LookupSong(string id) => Library.LookupSong(id);
    public Playlist? LookupPlaylist(string id) => Library.LookupPlaylist(id);

    public Task DeletePlaylists(string[] ids) => Library.DeletePlaylists(ids);

    public (IEnumerable<Album>, int) GetAlbums(int start, int limit) => (Library.AllAlbums.Skip(start).Take(limit), Library.AllAlbums.Count);
    public (IEnumerable<Song>, int) GetSongs(int start, int limit) => (Library.AllSongs.Skip(start).Take(limit), Library.AllSongs.Count);
    public (IEnumerable<Playlist>, int) GetPlaylists(int start, int limit) => (Library.AllPlaylists.Skip(start).Take(limit), Library.AllPlaylists.Count);
}
