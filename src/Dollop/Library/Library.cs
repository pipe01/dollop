using Dollop.API;
using Microsoft.Extensions.Logging;

namespace Dollop.Library;

internal class Library : ILibrary
{
    private class ItemCache<T>(Func<string, CancellationToken, Task<T?>> Fetcher)
    {
        private const int MaxCacheSize = 100;

        private readonly Dictionary<string, T> Cache = [];
        private readonly Queue<string> RecentlyAdded = [];

        private readonly SemaphoreSlim Lock = new(1, 1);

        public async Task Clear()
        {
            await Lock.WaitAsync();
            try
            {
                Cache.Clear();
                RecentlyAdded.Clear();
            }
            finally
            {
                Lock.Release();
            }
        }

        public async Task<T?> Get(string id, CancellationToken cancellationToken = default)
        {
            await Lock.WaitAsync(cancellationToken);
            try
            {
                if (Cache.TryGetValue(id, out var item))
                    return item;

                item = await Fetcher(id, cancellationToken);

                // Only cache if the item has been found
                if (item != null)
                {
                    Cache[id] = item;
                    RecentlyAdded.Enqueue(id);

                    while (RecentlyAdded.Count > MaxCacheSize)
                        Cache.Remove(RecentlyAdded.Dequeue());
                }

                return item;
            }
            finally
            {
                Lock.Release();
            }
        }
    }

    private readonly IConnectionManager<ILibraryProvider> ConnectionManager;
    private readonly ItemCache<Album> Albums;
    private readonly ItemCache<Song> Songs;
    private readonly ItemCache<Playlist> Playlists;
    private readonly ItemCache<Artist> Artists;
    private readonly ILogger<Library> logger;

    public ILibraryProvider? Provider => ConnectionManager.Current;

    private ILibraryProvider ProviderOrThrow => Provider ?? throw new InvalidOperationException("Library provider is not set.");

    public Library(ILogger<Library> Logger, IConnectionManager<ILibraryProvider> connectionManager)
    {
        logger = Logger;

        ConnectionManager = connectionManager;
        Albums = new((id, ct) => ProviderOrThrow.GetAlbum(id, ct));
        Songs = new((id, ct) => ProviderOrThrow.GetSong(id, ct));
        Playlists = new((id, ct) => ProviderOrThrow.GetPlaylist(id, ct));
        Artists = new((id, ct) => ProviderOrThrow.GetArtist(id, ct));
    }

    public async Task Reload(CancellationToken cancellationToken = default)
    {
        ProviderOrThrow.Reload();

        await Task.WhenAll(
            Albums.Clear(),
            Songs.Clear(),
            Playlists.Clear(),
            Artists.Clear()
        );
    }

    public Task<PageWithTotal<Album>> GetAlbums(int offset, int limit, CancellationToken cancellationToken = default)
        => ProviderOrThrow.GetAllAlbums(offset, limit, cancellationToken);
    public Task<PageWithTotal<Song>> GetSongs(int offset, int limit, CancellationToken cancellationToken = default)
        => ProviderOrThrow.GetAllSongs(offset, limit, cancellationToken);
    public Task<PageWithTotal<Playlist>> GetPlaylists(int offset, int limit, CancellationToken cancellationToken = default)
        => ProviderOrThrow.GetAllPlaylists(offset, limit, cancellationToken);
    public Task<PageWithTotal<Artist>> GetArtists(int offset, int limit, CancellationToken cancellationToken = default)
        => ProviderOrThrow.GetAllArtists(offset, limit, cancellationToken);

    public Task<Album?> GetAlbum(string id, CancellationToken cancellationToken = default) => Albums.Get(id, cancellationToken);
    public Task<Song?> GetSong(string id, CancellationToken cancellationToken = default) => Songs.Get(id, cancellationToken);
    public Task<Playlist?> GetPlaylist(string id, CancellationToken cancellationToken = default) => Playlists.Get(id, cancellationToken);
    public Task<Artist?> GetArtist(string id, CancellationToken cancellationToken = default) => Artists.Get(id, cancellationToken);

    public Task<PageWithTotal<Album>> GetArtistAlbums(string artistID, int offset, int limit, CancellationToken cancellationToken = default)
        => ProviderOrThrow.GetArtistAlbums(artistID, offset, limit, cancellationToken);

    public Task<PageWithTotal<Song>> GetContainerSongs(string containerID, int offset, int limit, CancellationToken cancellationToken = default)
        => ProviderOrThrow.GetContainerSongs(containerID, offset, limit, cancellationToken);

    public async Task DeletePlaylists(IEnumerable<string> ids, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Deleting playlists {PlaylistIDs}", ids);

        await ProviderOrThrow.DeletePlaylists(ids, cancellationToken);
    }

    public Task<PageWithTotal<LibraryItem>> GetSidebarItems(SidebarQueryOptions options, int offset, int limit, CancellationToken cancellationToken)
        => ProviderOrThrow.GetSidebarItems(options, offset, limit, cancellationToken);
}
