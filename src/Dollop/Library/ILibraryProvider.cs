namespace Dollop.Library;

public interface ILibraryProvider
{
    IAsyncEnumerable<Album> GetAllAlbums();
    IAsyncEnumerable<Song> GetAllSongs();
    IAsyncEnumerable<Playlist> GetAllPlaylists();
}
