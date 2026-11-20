namespace Dollop.API;

/// <summary>
/// Represents a provider for a music library, e.g. a local file system or a cloud service like Jellyfin.
/// </summary>
public interface ILibraryProvider
{
    /// <summary>
    /// Gets all albums in the library.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>An async enumerable that yields all albums in the library.</returns>
    IAsyncEnumerable<Album> GetAllAlbums(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all songs in the library.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>An async enumerable that yields all songs in the library.</returns>
    IAsyncEnumerable<Song> GetAllSongs(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all playlists in the library.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>An async enumerable that yields all playlists in the library.</returns>
    IAsyncEnumerable<Playlist> GetAllPlaylists(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all songs in a container.
    /// </summary>
    /// <remarks>A container is any item that can contain songs, e.g. an album or a playlist</remarks>
    /// <param name="containerID">The ID of the container to get songs from.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>An async enumerable that yields all songs in the container.</returns>
    IAsyncEnumerable<Song> GetContainerSongs(string containerID, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all items in a playlist.
    /// </summary>
    /// <remarks>
    /// This is different from <see cref="GetContainerSongs"/> in that it returns <see cref="PlaylistItem"/>s
    /// instead of <see cref="Song"/>s, which allows for identifying items in a playlist across reorderings.
    /// </remarks>
    /// <param name="playlistID">The ID of the playlist to get items from.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>An async enumerable that yields all items in the playlist.</returns>
    IAsyncEnumerable<PlaylistItem> GetPlaylistItems(string playlistID, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes playlists from the library.
    /// </summary>
    /// <param name="ids">The IDs of the playlists to delete.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task DeletePlaylists(IEnumerable<string> ids, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an audio stream for a song.
    /// </summary>
    /// <param name="songID">The ID of the song to get an audio stream for.</param>
    /// <param name="supportedFormats">If not null, the returned audio stream will be in one of the specified formats in order of preference.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>A stream of the audio data.</returns>
    Task<Stream> GetAudioStream(string songID, AudioFormat[]? supportedFormats, CancellationToken cancellationToken = default);
}
