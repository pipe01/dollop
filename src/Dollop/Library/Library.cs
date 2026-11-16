using Dollop.API;

namespace Dollop.Library;

internal class Library : ILibrary
{
    private readonly Dictionary<string, Album> Albums = [];
    private readonly Dictionary<string, Song> Songs = [];
    private readonly Dictionary<string, Playlist> Playlists = [];
    private readonly Dictionary<string, Song[]> ContainerSongs = [];
    private readonly Dictionary<string, Song[]> PlaylistItems = [];

    public IReadOnlyCollection<Album> AllAlbums => Albums.Values;
    public IReadOnlyCollection<Song> AllSongs => Songs.Values;
    public IReadOnlyCollection<Playlist> AllPlaylists => Playlists.Values;

    public ILibraryProvider? Provider { get; set; }

    private event Action? Loaded;
    private bool IsLoaded = false;
    private readonly SemaphoreSlim ReloadLock = new(1, 1);
    public async Task Reload(CancellationToken cancellationToken = default)
    {
        await ReloadLock.WaitAsync(cancellationToken);
        try
        {
            IsLoaded = false;
            await Task.WhenAll(ReloadAlbums(), ReloadSongs(), ReloadPlaylists());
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
            await foreach (var album in Provider!.GetAllAlbums(cancellationToken))
            {
                Albums.Add(album.LibraryID, album);
            }
        }
        async Task ReloadSongs()
        {
            Songs.Clear();
            await foreach (var song in Provider!.GetAllSongs(cancellationToken))
            {
                Songs.Add(song.LibraryID, song);
            }
        }
        async Task ReloadPlaylists()
        {
            Playlists.Clear();
            await foreach (var playlist in Provider!.GetAllPlaylists(cancellationToken))
            {
                Playlists.Add(playlist.LibraryID, playlist);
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

    public async Task<IReadOnlyList<Song>> GetContainerSongs(string containerID, CancellationToken cancellationToken = default)
    {
        if (!ContainerSongs.TryGetValue(containerID, out var songs))
            ContainerSongs[containerID] = songs = await Provider!.GetContainerSongs(containerID, cancellationToken).ToArrayAsync(cancellationToken);

        return songs;
    }

    public Task<IReadOnlyList<PlaylistItem>> GetPlaylistItems(string playlistID, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task DeletePlaylists(IEnumerable<string> ids, CancellationToken cancellationToken = default)
        => Provider!.DeletePlaylists(ids, cancellationToken);
}
