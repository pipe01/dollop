using Dollop.API;
using Microsoft.Extensions.Logging;

namespace Dollop.Library;

internal class Library(ILogger<Library> Logger) : ILibrary
{
    private readonly Dictionary<string, Album> Albums = [];
    private readonly Dictionary<string, Song> Songs = [];
    private readonly Dictionary<string, Playlist> Playlists = [];
    private readonly Dictionary<string, Artist> Artists = [];
    private readonly Dictionary<string, Song[]> ContainerSongs = [];
    private readonly Dictionary<string, Song[]> PlaylistItems = [];

    public IReadOnlyCollection<Album> AllAlbums => Albums.Values;
    public IReadOnlyCollection<Song> AllSongs => Songs.Values;
    public IReadOnlyCollection<Playlist> AllPlaylists => Playlists.Values;
    public IReadOnlyCollection<Artist> AllArtists => Artists.Values;

    public ILibraryProvider? Provider { get; set; }

    private ILibraryProvider ProviderOrThrow => Provider ?? throw new InvalidOperationException("Library provider is not set.");

    private event Action? Loaded;
    private bool IsLoaded = false;
    private readonly SemaphoreSlim ReloadLock = new(1, 1);
    public async Task Reload(CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Reloading library cache");

        await ReloadLock.WaitAsync(cancellationToken);
        try
        {
            IsLoaded = false;
            await Task.WhenAll(ReloadAlbums(), ReloadSongs(), ReloadPlaylists(), ReloadArtists());
            IsLoaded = true;
        }
        finally
        {
            ReloadLock.Release();
        }

        Loaded?.Invoke();

        async Task ReloadAlbums()
        {
            Albums.Clear();
            await foreach (var album in ProviderOrThrow.GetAllAlbums(cancellationToken))
            {
                Albums.Add(album.Id, album);
            }
        }
        async Task ReloadSongs()
        {
            Songs.Clear();
            await foreach (var song in ProviderOrThrow.GetAllSongs(cancellationToken))
            {
                Songs.Add(song.Id, song);
            }
        }
        async Task ReloadPlaylists()
        {
            Playlists.Clear();
            await foreach (var playlist in ProviderOrThrow.GetAllPlaylists(cancellationToken))
            {
                Playlists.Add(playlist.Id, playlist);
            }
        }
        async Task ReloadArtists()
        {
            Artists.Clear();
            await foreach (var artist in ProviderOrThrow.GetAllArtists(cancellationToken))
            {
                Artists.Add(artist.Id, artist);
            }
        }
    }

    public async Task WaitForLoad(CancellationToken cancellationToken = default)
    {
        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnLoaded() => tcs.TrySetResult();

        await ReloadLock.WaitAsync(cancellationToken);
        try
        {
            if (IsLoaded)
                return;
            Loaded += OnLoaded;
        }
        finally
        {
            ReloadLock.Release();
        }

        try
        {
            await tcs.Task.WaitAsync(cancellationToken);
        }
        finally
        {
            Loaded -= OnLoaded;
        }
    }

    public async Task<Album?> LookupAlbum(string id, CancellationToken cancellationToken = default)
    {
        await WaitForLoad(cancellationToken);
        return Albums.GetValueOrDefault(id);
    }
    public async Task<Song?> LookupSong(string id, CancellationToken cancellationToken = default)
    {
        await WaitForLoad(cancellationToken);
        return Songs.GetValueOrDefault(id);
    }
    public async Task<Playlist?> LookupPlaylist(string id, CancellationToken cancellationToken = default)
    {
        await WaitForLoad(cancellationToken);
        return Playlists.GetValueOrDefault(id);
    }
    public async Task<Artist?> LookupArtist(string id, CancellationToken cancellationToken = default)
    {
        await WaitForLoad(cancellationToken);
        return Artists.GetValueOrDefault(id);
    }

    public async Task<IReadOnlyList<Song>> GetContainerSongs(string containerID, CancellationToken cancellationToken = default)
    {
        if (!ContainerSongs.TryGetValue(containerID, out var songs))
            ContainerSongs[containerID] = songs = await ProviderOrThrow.GetContainerSongs(containerID, cancellationToken).ToArrayAsync(cancellationToken);

        return songs;
    }

    public Task<IReadOnlyList<PlaylistItem>> GetPlaylistItems(string playlistID, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public async Task DeletePlaylists(IEnumerable<string> ids, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("Deleting playlists {PlaylistIDs}", ids);

        await ProviderOrThrow.DeletePlaylists(ids, cancellationToken);

        foreach (var id in ids)
        {
            Playlists.Remove(id);
        }
    }
}
