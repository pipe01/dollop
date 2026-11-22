namespace Dollop.API;

/// <summary>
/// Represents a locally cached view of a remote library as seen through a <see cref="ILibraryProvider"/>.
/// </summary>
/// <remarks>This interface is not meant to be implemented by plugins.</remarks>
public interface ILibrary
{
    /// <summary>
    /// Gets or sets the <see cref="ILibraryProvider"/> that provides access to the library.
    /// </summary>
    ILibraryProvider? Provider { get; set; }

    /// <summary>
    /// Gets a collection of all albums in the library.
    /// </summary>
    IReadOnlyCollection<Album> AllAlbums { get; }

    /// <summary>
    /// Gets a collection of all songs in the library.
    /// </summary>
    IReadOnlyCollection<Song> AllSongs { get; }

    /// <summary>
    /// Gets a collection of all playlists in the library.
    /// </summary>
    IReadOnlyCollection<Playlist> AllPlaylists { get; }

    /// <summary>
    /// Gets a collection of all artists in the library.
    /// </summary>
    IReadOnlyCollection<Artist> AllArtists { get; }

    /// <summary>
    /// Reloads all cached data. This will clear all cached data and repopulate it from the provider.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task Reload(CancellationToken cancellationToken = default);

    /// <summary>
    /// Waits for the library to finish loading. If the library is already loaded, this will return immediately.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task WaitForLoad(CancellationToken cancellationToken = default);

    /// <summary>
    /// Looks up an album by ID. Returns null if the item is not found.
    /// Returns a cached object if the album has already been loaded, otherwise it will fetch the album from the provider.
    /// </summary>
    /// <param name="id">The ID of the album to look up.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The album if found, otherwise null.</returns>
    Task<Album?> LookupAlbum(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Looks up a song by ID. Returns null if the item is not found.
    /// Returns a cached object if the song has already been loaded, otherwise it will fetch the song from the provider.
    /// </summary>
    /// <param name="id">The ID of the song to look up.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The song if found, otherwise null.</returns>
    Task<Song?> LookupSong(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Looks up a playlist by ID. Returns null if the item is not found.
    /// Returns a cached object if the playlist has already been loaded, otherwise it will fetch the playlist from the provider.
    /// </summary>
    /// <param name="id">The ID of the playlist to look up.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The playlist if found, otherwise null.</returns>
    Task<Playlist?> LookupPlaylist(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Looks up an artist by ID. Returns null if the item is not found.
    /// Returns a cached object if the artist has already been loaded, otherwise it will fetch the artist from the provider.
    /// </summary>
    /// <param name="id">The ID of the artist to look up.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The artist if found, otherwise null.</returns>
    Task<Artist?> LookupArtist(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the songs in a container, i.e. an album or a playlist.
    /// </summary>
    /// <param name="containerID">The ID of the container to get songs from.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task<IReadOnlyList<Song>> GetContainerSongs(string containerID, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the items in a playlist, where each item represents a song in a given position within the playlist.
    /// </summary>
    /// <param name="playlistID">The ID of the playlist to get items from.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task<IReadOnlyList<PlaylistItem>> GetPlaylistItems(string playlistID, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the playlists with the given IDs from the library. This will remove them from the cache and also delete them from the provider.
    /// </summary>
    /// <param name="ids">The IDs of the playlists to delete.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task DeletePlaylists(IEnumerable<string> ids, CancellationToken cancellationToken = default);
}
