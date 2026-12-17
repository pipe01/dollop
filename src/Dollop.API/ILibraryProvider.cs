namespace Dollop.API;

/// <summary>
/// Represents a stream of encoded audio data along with its format.
/// </summary>
/// <param name="DataStream">The stream of encoded audio data.</param>
/// <param name="Format">The format of the audio data.</param>
public record AudioStream(Stream DataStream, AudioFormat Format);

/// <summary>
/// Specifies the order in which items are returned by <see cref="ILibraryProvider.GetSidebarItems"/>.
/// </summary>
public enum SidebarQuerySortOrder
{
    /// <summary>
    /// Most recently played items first.
    /// </summary>
    Recents,

    /// <summary>
    /// Most recently added items first.
    /// </summary>
    RecentlyAdded,

    /// <summary>
    /// Items sorted alphabetically by name.
    /// </summary>
    Alphabetical,
}

/// <summary>
/// Represents the options used to query the items shown in the sidebar.
/// </summary>
/// <param name="SortOrder">The order in which to return the items.</param>
/// <param name="Query">If not null, only items matching this search term are returned.</param>
/// <param name="OnlyKind">If not null, only items of this kind are returned.</param>
public record SidebarQueryOptions(SidebarQuerySortOrder SortOrder, string? Query, LibraryItemKind? OnlyKind);

/// <summary>
/// Represents a provider for a music library, e.g. a local file system or a cloud service like Jellyfin.
/// </summary>
public interface ILibraryProvider
{
    /// <summary>
    /// Represents a section of the home screen, which consists of a title and a set of library items.
    /// </summary>
    /// <param name="Id">The ID of this section, only used to identify the section when calling <see cref="GetHomeScreenSectionItems"/>.</param>
    /// <param name="Title">The title of the home screen section.</param>
    public record HomeScreenSection(string Id, string Title);

    /// <summary>
    /// Raised when the library's contents change on the server, so that cached views can be refreshed.
    /// </summary>
    event Action Updated;

    /// <summary>
    /// Called when the user triggers a library reload.
    /// This should clear any in-memory caches that the provider uses so that the next call to any method returns
    /// fresh data from the server.
    /// </summary>
    void Reload();

    /// <summary>
    /// Gets all albums in the library.
    /// </summary>
    /// <param name="offset">The number of albums to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of albums to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The albums in the requested page, along with the total number of albums in the library.</returns>
    Task<PageWithTotal<Album>> GetAllAlbums(int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all songs in the library.
    /// </summary>
    /// <param name="offset">The number of songs to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of songs to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The songs in the requested page, along with the total number of songs in the library.</returns>
    Task<PageWithTotal<Song>> GetAllSongs(int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all playlists in the library.
    /// </summary>
    /// <param name="offset">The number of playlists to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of playlists to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The playlists in the requested page, along with the total number of playlists in the library.</returns>
    Task<PageWithTotal<Playlist>> GetAllPlaylists(int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all artists in the library.
    /// </summary>
    /// <param name="offset">The number of artists to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of artists to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The artists in the requested page, along with the total number of artists in the library.</returns>
    Task<PageWithTotal<Artist>> GetAllArtists(int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a single album by ID.
    /// </summary>
    /// <param name="id">The ID of the album to get.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The album if found, otherwise null.</returns>
    Task<Album?> GetAlbum(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a single song by ID.
    /// </summary>
    /// <param name="id">The ID of the song to get.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The song if found, otherwise null.</returns>
    Task<Song?> GetSong(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a single playlist by ID.
    /// </summary>
    /// <param name="id">The ID of the playlist to get.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The playlist if found, otherwise null.</returns>
    Task<Playlist?> GetPlaylist(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a single artist by ID.
    /// </summary>
    /// <param name="id">The ID of the artist to get.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The artist if found, otherwise null.</returns>
    Task<Artist?> GetArtist(string id, CancellationToken cancellationToken = default);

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
    /// Gets all songs in a container.
    /// </summary>
    /// <remarks>A container is any item that can contain songs, e.g. an album or a playlist</remarks>
    /// <param name="containerID">The ID of the container to get songs from.</param>
    /// <param name="offset">The number of songs to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of songs to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The songs in the requested page, along with the total number of songs in the container.</returns>
    Task<PageWithTotal<Song>> GetContainerSongs(string containerID, int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all items in a playlist.
    /// </summary>
    /// <remarks>
    /// This is different from <see cref="GetContainerSongs"/> in that it returns <see cref="PlaylistItem"/>s
    /// instead of <see cref="Song"/>s, which allows for identifying items in a playlist across reorderings.
    /// </remarks>
    /// <param name="playlistID">The ID of the playlist to get items from.</param>
    /// <param name="offset">The number of items to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of items to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The items in the requested page, along with the total number of items in the playlist.</returns>
    Task<PageWithTotal<PlaylistItem>> GetPlaylistItems(string playlistID, int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes playlists from the library.
    /// </summary>
    /// <param name="ids">The IDs of the playlists to delete.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task DeletePlaylists(IEnumerable<string> ids, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new playlist in the library.
    /// </summary>
    /// <param name="name">The name of the new playlist.</param>
    /// <param name="initialSongs">The IDs of the songs to add to the playlist upon creation, in order. May be empty.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The ID of the newly created playlist.</returns>
    Task<string> CreatePlaylist(string name, IEnumerable<string> initialSongs, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves an item within a playlist to a new position.
    /// </summary>
    /// <param name="playlistId">The ID of the playlist containing the item.</param>
    /// <param name="playlistItemId">The ID of the <see cref="PlaylistItem"/> to move, as returned by <see cref="GetPlaylistItems"/>.</param>
    /// <param name="toIndex">The zero-based index the item should end up at.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task MovePlaylistItem(string playlistId, string playlistItemId, int toIndex, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes items from a playlist.
    /// </summary>
    /// <param name="playlistId">The ID of the playlist to remove items from.</param>
    /// <param name="playlistItemId">The IDs of the <see cref="PlaylistItem"/>s to remove, as returned by <see cref="GetPlaylistItems"/>.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task RemovePlaylistItems(string playlistId, IEnumerable<string> playlistItemId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Appends songs to the end of a playlist.
    /// </summary>
    /// <param name="playlistId">The ID of the playlist to add songs to.</param>
    /// <param name="songItemIds">The IDs of the songs to add, in order.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task AddPlaylistItems(string playlistId, IEnumerable<string> songItemIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an audio stream for a song.
    /// </summary>
    /// <param name="songID">The ID of the song to get an audio stream for.</param>
    /// <param name="supportedFormats">If not null, the returned audio stream will be in one of the specified formats in order of preference.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>A stream of the audio data.</returns>
    Task<AudioStream> GetAudioStream(string songID, AudioFormat[]? supportedFormats, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the sections to show on the home screen, e.g. frequent songs, recently added, etc.
    /// </summary>
    Task<IReadOnlyCollection<HomeScreenSection>> GetHomeScreenSections();

    /// <summary>
    /// The library items to show in the home section identified by <paramref name="sectionId"/>.
    /// </summary>
    /// <param name="sectionId">The section ID as returned by <see cref="GetHomeScreenSections"/>.</param>
    /// <param name="limit">The maximum number of items to return.</param>
    /// <returns>A collection of the items in the section.</returns>
    Task<IReadOnlyCollection<LibraryItem>> GetHomeScreenSectionItems(string sectionId, int limit);

    /// <summary>
    /// Gets the most played songs by a given artist.
    /// </summary>
    /// <param name="artistId">The ID of the artist to get the most played songs for.</param>
    /// <param name="limit">The maximum number of songs to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>A collection of the most played songs by the artist, along with the number of times each has been played.</returns>
    Task<IReadOnlyCollection<SongWithPlayCount>> GetMostPlayedArtistSongs(string artistId, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the library items to show in the sidebar, e.g. albums, playlists and artists.
    /// </summary>
    /// <param name="options">The sort order and filters to apply to the items.</param>
    /// <param name="offset">The number of items to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of items to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The items in the requested page, along with the total number of items matching the query.</returns>
    Task<PageWithTotal<LibraryItem>> GetSidebarItems(SidebarQueryOptions options, int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds the artist in the library that matches a MusicBrainz artist ID.
    /// </summary>
    /// <param name="mbId">The MusicBrainz artist ID.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The ID of the artist in the library, or <see langword="null"/> if no artist matches.</returns>
    Task<string?> GetArtistIdFromMbid(Guid mbId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds the album in the library that matches a MusicBrainz release group ID.
    /// </summary>
    /// <param name="mbId">The MusicBrainz release group ID.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The ID of the album in the library, or <see langword="null"/> if no album matches.</returns>
    Task<string?> GetAlbumIdFromMbid(Guid mbId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches the library for items matching a search term.
    /// </summary>
    /// <param name="query">The search term.</param>
    /// <param name="includeKinds">The kinds of items to return. If empty, no items are returned.</param>
    /// <param name="offset">The number of items to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of items to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The items in the requested page, along with the total number of matching items.</returns>
    Task<PageWithTotal<LibraryItem>> Search(string query, IReadOnlySet<LibraryItemKind> includeKinds, int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the lyrics of a song.
    /// </summary>
    /// <param name="songId">The ID of the song to get the lyrics for.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The lyrics of the song, or <see langword="null"/> if the song has no lyrics available.</returns>
    Task<Lyrics?> GetLyrics(string songId, CancellationToken cancellationToken = default);
}
