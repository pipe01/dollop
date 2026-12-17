using Dollop.API;
using Dollop.Plugins.Interface.Desktop.RPC;

namespace Dollop.Plugins.Interface.Desktop.Controllers;

internal class LibraryController : IController
{
    public event Action<bool>? Loaded;
    private bool IsFirstLoad = true;

    public event Action? Updated;

    private readonly ILibrary Library;

    public LibraryController(ILibrary library, IConnectionManager<ILibraryProvider> manager)
    {
        Library = library;

        manager.CurrentObservable.Subscribe(provider =>
        {
            provider?.Updated += () => Updated?.Invoke();
        });
    }

    public async Task Reload(CancellationToken cancellationToken = default)
    {
        await Library.Reload(cancellationToken);

        Loaded?.Invoke(IsFirstLoad);
        IsFirstLoad = false;
    }

    public Task<Album?> GetAlbum(string id, CancellationToken cancellationToken = default) => Library.GetAlbum(id, cancellationToken);
    public Task<Song?> GetSong(string id, CancellationToken cancellationToken = default) => Library.GetSong(id, cancellationToken);
    public Task<Playlist?> GetPlaylist(string id, CancellationToken cancellationToken = default) => Library.GetPlaylist(id, cancellationToken);
    public Task<Artist?> GetArtist(string id, CancellationToken cancellationToken = default) => Library.GetArtist(id, cancellationToken);

    public Task DeletePlaylists(string[] ids, CancellationToken cancellationToken = default) => Library.DeletePlaylists(ids, cancellationToken);
    public Task<string> CreatePlaylist(string name, IEnumerable<string> initialSongs, CancellationToken cancellationToken = default)
        => Library.Provider!.CreatePlaylist(name, initialSongs, cancellationToken);
    public Task MovePlaylistItem(string playlistId, string itemId, int toIndex, CancellationToken cancellationToken = default)
        => Library.Provider!.MovePlaylistItem(playlistId, itemId, toIndex, cancellationToken);
    public Task RemovePlaylistItems(string playlistId, IEnumerable<string> itemIds, CancellationToken cancellationToken = default)
        => Library.Provider!.RemovePlaylistItems(playlistId, itemIds, cancellationToken);
    public Task AddPlaylistItems(string playlistId, IEnumerable<string> itemIds, CancellationToken cancellationToken = default)
        => Library.Provider!.AddPlaylistItems(playlistId, itemIds, cancellationToken);

    public Task<PageWithTotal<Album>> GetAlbums(int start, int limit, CancellationToken cancellationToken = default)
        => Library.GetAlbums(start, limit, cancellationToken);
    public Task<PageWithTotal<Song>> GetSongs(int start, int limit, CancellationToken cancellationToken = default)
        => Library.GetSongs(start, limit, cancellationToken);
    public Task<PageWithTotal<Playlist>> GetPlaylists(int start, int limit, CancellationToken cancellationToken = default)
        => Library.GetPlaylists(start, limit, cancellationToken);

    public Task<PageWithTotal<Album>> GetArtistAlbums(string artistID, int offset, int limit, CancellationToken cancellationToken = default)
        => Library.GetArtistAlbums(artistID, offset, limit, cancellationToken);

    public Task<PageWithTotal<Song>> GetContainerSongs(string containerID, int start, int limit, CancellationToken cancellationToken = default)
        => Library.GetContainerSongs(containerID, start, limit, cancellationToken);

    public Task<IReadOnlyCollection<ILibraryProvider.HomeScreenSection>> GetHomeScreenSections()
        => Library.Provider!.GetHomeScreenSections();

    public Task<IReadOnlyCollection<LibraryItem>> GetHomeScreenSectionItems(string sectionId, int limit)
        => Library.Provider!.GetHomeScreenSectionItems(sectionId, limit);

    public Task<IReadOnlyCollection<SongWithPlayCount>> GetMostPlayedArtistSongs(string artistId, int limit, CancellationToken cancellationToken = default)
        => Library.Provider!.GetMostPlayedArtistSongs(artistId, limit, cancellationToken);

    public Task<PageWithTotal<LibraryItem>> GetSidebarItems(SidebarQueryOptions options, int offset, int limit, CancellationToken cancellationToken)
        => Library.Provider!.GetSidebarItems(options, offset, limit, cancellationToken);

    public Task<PageWithTotal<PlaylistItem>> GetPlaylistItems(string playlistID, int offset, int limit, CancellationToken cancellationToken = default)
        => Library.Provider!.GetPlaylistItems(playlistID, offset, limit, cancellationToken);

    public Task<PageWithTotal<LibraryItem>> Search(string query, IReadOnlySet<LibraryItemKind> includeKinds, int offset, int limit, CancellationToken cancellationToken = default)
        => Library.Provider!.Search(query, includeKinds, offset, limit, cancellationToken);

    public Task<Lyrics?> GetLyrics(string songId, CancellationToken cancellationToken = default)
        => Library.Provider!.GetLyrics(songId, cancellationToken);
}
