namespace Dollop.API;

public interface ILibraryProvider
{
    IAsyncEnumerable<Album> GetAllAlbums(CancellationToken cancellationToken = default);
    IAsyncEnumerable<Song> GetAllSongs(CancellationToken cancellationToken = default);
    IAsyncEnumerable<Playlist> GetAllPlaylists(CancellationToken cancellationToken = default);

    IAsyncEnumerable<Song> GetContainerSongs(string containerID, CancellationToken cancellationToken = default);
    IAsyncEnumerable<PlaylistItem> GetPlaylistItems(string playlistID, CancellationToken cancellationToken = default);

    Task DeletePlaylists(IEnumerable<string> ids, CancellationToken cancellationToken = default);

    Task<Stream> GetAudioStream(string songID, AudioFormat[]? supportedFormats, CancellationToken cancellationToken = default);
}
