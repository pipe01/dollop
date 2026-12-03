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
    /// Gets a page of albums in the library from the provider. Returned albums are cached for lookup.
    /// </summary>
    /// <param name="offset">The number of albums to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of albums to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The requested page along with the total number of albums in the library.</returns>
    Task<PageWithTotal<Album>> GetAlbums(int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a page of songs in the library from the provider. Returned songs are cached for lookup.
    /// </summary>
    /// <param name="offset">The number of songs to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of songs to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The requested page along with the total number of songs in the library.</returns>
    Task<PageWithTotal<Song>> GetSongs(int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a page of playlists in the library from the provider. Returned playlists are cached for lookup.
    /// </summary>
    /// <param name="offset">The number of playlists to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of playlists to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The requested page along with the total number of playlists in the library.</returns>
    Task<PageWithTotal<Playlist>> GetPlaylists(int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a page of artists in the library from the provider. Returned artists are cached for lookup.
    /// </summary>
    /// <param name="offset">The number of artists to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of artists to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The requested page along with the total number of artists in the library.</returns>
    Task<PageWithTotal<Artist>> GetArtists(int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a single album by ID directly from the provider.
    /// </summary>
    /// <param name="id">The ID of the album to get.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The album if found, otherwise null.</returns>
    Task<Album?> GetAlbum(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a single song by ID directly from the provider.
    /// </summary>
    /// <param name="id">The ID of the song to get.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The song if found, otherwise null.</returns>
    Task<Song?> GetSong(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a single playlist by ID directly from the provider.
    /// </summary>
    /// <param name="id">The ID of the playlist to get.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The playlist if found, otherwise null.</returns>
    Task<Playlist?> GetPlaylist(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a single artist by ID directly from the provider.
    /// </summary>
    /// <param name="id">The ID of the artist to get.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The artist if found, otherwise null.</returns>
    Task<Artist?> GetArtist(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reloads all cached data. This will clear all cached data and later repopulate it from the provider.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task Reload(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all albums that belong (at least in part) to an the artist identified by <paramref name="artistID"/>.
    /// </summary>
    /// <param name="artistID">The artist whose albums to return.</param>
    /// <param name="offset">The number of items to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of items to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The albums in the requested page, along with the total number of albums by the artist.</returns>
    Task<PageWithTotal<Album>> GetArtistAlbums(string artistID, int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the songs in a container, i.e. an album or a playlist.
    /// </summary>
    /// <param name="containerID">The ID of the container to get songs from.</param>
    /// <param name="offset">The number of songs to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of songs to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task<PageWithTotal<Song>> GetContainerSongs(string containerID, int offset, int limit, CancellationToken cancellationToken = default);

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

    /// <summary>
    /// Gets the library items to show in the sidebar, e.g. albums, playlists and artists.
    /// </summary>
    /// <param name="options">The sort order and filters to apply to the items.</param>
    /// <param name="offset">The number of items to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of items to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The items in the requested page, along with the total number of items matching the query.</returns>
    Task<PageWithTotal<LibraryItem>> GetSidebarItems(SidebarQueryOptions options, int offset, int limit, CancellationToken cancellationToken);
}
