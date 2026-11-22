using Dollop.API;
using Dollop.Plugins.Interface.Desktop.RPC;

namespace Dollop.Plugins.Interface.Desktop.Controllers;

internal class LibraryController(ILibrary Library) : IController
{
    public event Action<bool>? Loaded;
    private bool IsFirstLoad = true;

    public async Task Reload(CancellationToken cancellationToken = default)
    {
        await Library.Reload(cancellationToken);

        Loaded?.Invoke(IsFirstLoad);
        IsFirstLoad = false;
    }

    public Task<Album?> LookupAlbum(string id, CancellationToken cancellationToken = default) => Library.LookupAlbum(id, cancellationToken);
    public Task<Song?> LookupSong(string id, CancellationToken cancellationToken = default) => Library.LookupSong(id, cancellationToken);
    public Task<Playlist?> LookupPlaylist(string id, CancellationToken cancellationToken = default) => Library.LookupPlaylist(id, cancellationToken);
    public Task<Artist?> LookupArtist(string id, CancellationToken cancellationToken = default) => Library.LookupArtist(id, cancellationToken);

    public Task DeletePlaylists(string[] ids, CancellationToken cancellationToken = default) => Library.DeletePlaylists(ids, cancellationToken);

    public record PageWithTotal<T>(IEnumerable<T> Page, int Total);
    public async Task<PageWithTotal<Album>> GetAlbums(int start, int limit, CancellationToken cancellationToken = default)
    {
        await Library.WaitForLoad(cancellationToken);
        return new(Library.AllAlbums.Skip(start).Take(limit), Library.AllAlbums.Count);
    }
    public async Task<PageWithTotal<Song>> GetSongs(int start, int limit, CancellationToken cancellationToken = default)
    {
        await Library.WaitForLoad(cancellationToken);
        return new(Library.AllSongs.Skip(start).Take(limit), Library.AllSongs.Count);
    }
    public async Task<PageWithTotal<Playlist>> GetPlaylists(int start, int limit, CancellationToken cancellationToken = default)
    {
        await Library.WaitForLoad(cancellationToken);
        return new(Library.AllPlaylists.Skip(start).Take(limit), Library.AllPlaylists.Count);
    }

    public Task<IReadOnlyList<Song>> GetContainerSongs(string containerID, CancellationToken cancellationToken = default)
        => Library.GetContainerSongs(containerID, cancellationToken);

    public Task<IReadOnlyCollection<ILibraryProvider.HomeScreenSection>> GetHomeScreenSections()
        => Library.Provider!.GetHomeScreenSections();

    public Task<IReadOnlyCollection<LibraryItem>> GetHomeScreenSectionItems(string sectionId, int limit)
        => Library.Provider!.GetHomeScreenSectionItems(sectionId, limit);
}
