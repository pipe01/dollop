namespace Dollop.Library;

public interface ILibraryProvider
{
    IAsyncEnumerable<Album> GetAllAlbums();
    IAsyncEnumerable<Song> GetAllSongs();
    IAsyncEnumerable<Playlist> GetAllPlaylists();

    IAsyncEnumerable<Song> GetContainerSongs(string containerID);
    IAsyncEnumerable<PlaylistItem> GetPlaylistItems(string playlistID);

    Task DeletePlaylists(IEnumerable<string> ids);

    Task<Stream> GetAudioStream(string songID);
}
