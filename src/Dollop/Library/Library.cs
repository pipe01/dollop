namespace Dollop.Library;

public interface ILibrary
{
    IReadOnlyCollection<Album> AllAlbums { get; }
    IReadOnlyCollection<Song> AllSongs { get; }
    IReadOnlyCollection<Playlist> AllPlaylists { get; }

    Task Refresh();

    Album? LookupAlbum(string id);
    Song? LookupSong(string id);
    Playlist? LookupPlaylist(string id);

    Task<IReadOnlyList<Song>> GetContainerSongs(string containerID);
    Task<IReadOnlyList<PlaylistItem>> GetPlaylistItems(string playlistID);

    Task DeletePlaylists(IEnumerable<string> ids);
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

    public async Task Refresh()
    {
        await Task.WhenAll(ReloadAlbums(), ReloadSongs(), ReloadPlaylists());

        async Task ReloadAlbums()
        {
            Albums.Clear();
            await foreach (var album in CurrentProvider.Current!.GetAllAlbums())
            {
                Albums.Add(album.LibraryID, album);
            }
        }
        async Task ReloadSongs()
        {
            Songs.Clear();
            await foreach (var song in CurrentProvider.Current!.GetAllSongs())
            {
                Songs.Add(song.LibraryID, song);
            }
        }
        async Task ReloadPlaylists()
        {
            Playlists.Clear();
            await foreach (var playlist in CurrentProvider.Current!.GetAllPlaylists())
            {
                Playlists.Add(playlist.LibraryID, playlist);
            }
        }
    }

    public Album? LookupAlbum(string id) => Albums.GetValueOrDefault(id);
    public Song? LookupSong(string id) => Songs.GetValueOrDefault(id);
    public Playlist? LookupPlaylist(string id) => Playlists.GetValueOrDefault(id);

    public async Task<IReadOnlyList<Song>> GetContainerSongs(string containerID)
    {
        if (!ContainerSongs.TryGetValue(containerID, out var songs))
            ContainerSongs[containerID] = songs = await CurrentProvider.Current!.GetContainerSongs(containerID).ToArrayAsync();

        return songs;
    }

    public Task<IReadOnlyList<PlaylistItem>> GetPlaylistItems(string playlistID)
    {
        throw new NotImplementedException();
    }

    public Task DeletePlaylists(IEnumerable<string> ids) => CurrentProvider.Current!.DeletePlaylists(ids);
}
