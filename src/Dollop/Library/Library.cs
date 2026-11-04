namespace Dollop.Library;

public interface ILibrary
{
    Task Refresh();
    Album? LookupAlbum(string id);
    Song? LookupSong(string id);
}

internal class Library(CurrentLibraryProvider CurrentProvider) : ILibrary
{
    private readonly Dictionary<string, Album> Albums = [];
    private readonly Dictionary<string, Song> Songs = [];

    public async Task Refresh()
    {
        await Task.WhenAll(ReloadAlbums(), ReloadSongs());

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
    }

    public Album? LookupAlbum(string id) => Albums.GetValueOrDefault(id);
    public Song? LookupSong(string id) => Songs.GetValueOrDefault(id);
}
