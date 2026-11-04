using Dollop.Desktop.RPC;

namespace Dollop.Library;

internal class LibraryController(ILibrary Library) : IController
{
    public Task Refresh() => Library.Refresh();

    public Album? LookupAlbum(string id) => Library.LookupAlbum(id);
    public Song? LookupSong(string id) => Library.LookupSong(id);
    public Playlist? LookupPlaylist(string id) => Library.LookupPlaylist(id);
}
