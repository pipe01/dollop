namespace Dollop.Library;

public interface ILibrary
{
    Task Refresh();
    Album? LookupAlbum(string id);
    Song? LookupSong(string id);
    Playlist? LookupPlaylist(string id);
}

internal class Library(CurrentLibraryProvider CurrentProvider) : ILibrary
{
    private readonly Dictionary<string, Album> Albums = [];
    private readonly Dictionary<string, Song> Songs = [];
    private readonly Dictionary<string, Playlist> Playlists = [];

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
}
