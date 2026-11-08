using Dollop.API;

namespace Dollop.Library;

public interface ILibrary
{
    IReadOnlyCollection<Album> AllAlbums { get; }
    IReadOnlyCollection<Song> AllSongs { get; }
    IReadOnlyCollection<Playlist> AllPlaylists { get; }

    ILibraryProvider? Provider { get; }

    Task Reload(CancellationToken cancellationToken = default);
    Task WaitForLoad(CancellationToken cancellationToken = default);

    Task<Album?> LookupAlbum(string id, CancellationToken cancellationToken = default);
    Task<Song?> LookupSong(string id, CancellationToken cancellationToken = default);
    Task<Playlist?> LookupPlaylist(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Song>> GetContainerSongs(string containerID, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlaylistItem>> GetPlaylistItems(string playlistID, CancellationToken cancellationToken = default);

    Task DeletePlaylists(IEnumerable<string> ids, CancellationToken cancellationToken = default);
}

internal class Library(CurrentLibraryProvider CurrentProvider) : ILibrary
{
    private readonly Dictionary<string, Album> Albums = [];
    private readonly Dictionary<string, Song> Songs = [];
    private readonly Dictionary<string, Playlist> Playlists = [];
    private readonly Dictionary<string, Song[]> ContainerSongs = [];
    private readonly Dictionary<string, Song[]> PlaylistItems = [];

    public IReadOnlyCollection<Album> AllAlbums => Albums.Values;
    public IReadOnlyCollection<Song> AllSongs => Songs.Values;
    public IReadOnlyCollection<Playlist> AllPlaylists => Playlists.Values;

    public ILibraryProvider? Provider => CurrentProvider.Current;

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
            await foreach (var album in CurrentProvider.Current!.GetAllAlbums(cancellationToken))
            {
                Albums.Add(album.LibraryID, album);
            }
        }
        async Task ReloadSongs()
        {
            Songs.Clear();
            await foreach (var song in CurrentProvider.Current!.GetAllSongs(cancellationToken))
            {
                Songs.Add(song.LibraryID, song);
            }
        }
        async Task ReloadPlaylists()
        {
            Playlists.Clear();
            await foreach (var playlist in CurrentProvider.Current!.GetAllPlaylists(cancellationToken))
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
            ContainerSongs[containerID] = songs = await CurrentProvider.Current!.GetContainerSongs(containerID, cancellationToken).ToArrayAsync(cancellationToken);

        return songs;
    }

    public Task<IReadOnlyList<PlaylistItem>> GetPlaylistItems(string playlistID, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task DeletePlaylists(IEnumerable<string> ids, CancellationToken cancellationToken = default)
        => CurrentProvider.Current!.DeletePlaylists(ids, cancellationToken);
}
