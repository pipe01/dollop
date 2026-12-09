namespace Dollop.API.Finder;

/// <summary>
/// Represents a service that finds and downloads music that isn't in the library yet, e.g. Lidarr.
/// </summary>
/// <remarks>
/// IDs passed to and returned by a finder are its own, and are unrelated to library IDs. Results link back to the
/// library by their <c>LibraryId</c>, resolved by MusicBrainz ID.
/// </remarks>
public interface IFinder
{
    /// <summary>
    /// Gets information about the finder to show to the user.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The finder's details.</returns>
    Task<FinderDetails> GetDetails(CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches for albums and artists, including ones the finder doesn't track yet.
    /// </summary>
    /// <param name="query">The search term.</param>
    /// <param name="kind">If not null, only results of this kind are returned.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The matching albums and artists.</returns>
    Task<IReadOnlyList<SearchResult>> Search(string query, SearchResultKind? kind = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all artists tracked by the finder.
    /// </summary>
    /// <param name="offset">The number of artists to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of artists to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The artists in the requested page, along with the total number of tracked artists.</returns>
    Task<PageWithTotal<FoundArtist>> GetAllArtists(int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an artist by ID.
    /// </summary>
    /// <param name="id">The finder's ID of the artist.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The artist, or <see langword="null"/> if it wasn't found.</returns>
    Task<FoundArtist?> GetArtist(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an album by ID, along with its tracks, releases and other details.
    /// </summary>
    /// <param name="id">The finder's ID of the album.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The album's details, or <see langword="null"/> if it wasn't found.</returns>
    Task<FoundAlbumDetails?> GetAlbum(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the albums of an artist, newest first.
    /// </summary>
    /// <param name="artistId">The finder's ID of the artist.</param>
    /// <param name="offset">The number of albums to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of albums to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The albums in the requested page, along with the total number of albums by the artist.</returns>
    Task<PageWithTotal<FoundAlbum>> GetArtistAlbums(string artistId, int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the items in the finder's download queue.
    /// </summary>
    /// <param name="artistIds">If not null, only items by these artists (by finder ID) are returned.</param>
    /// <param name="offset">The number of items to skip before starting to return results.</param>
    /// <param name="limit">The maximum number of items to return.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The items in the requested page, along with the total number of items in the queue.</returns>
    Task<PageWithTotal<DownloadingItem>> GetDownloadingItems(string[]? artistIds, int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets whether the finder monitors albums, i.e. whether it will look for and download them.
    /// </summary>
    /// <param name="ids">The finder's IDs of the albums.</param>
    /// <param name="monitored">Whether the albums should be monitored.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task SetAlbumsMonitored(string[] ids, bool monitored, CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts a search for downloads of albums. Returns once the search has been queued, not when it finishes.
    /// </summary>
    /// <param name="ids">The finder's IDs of the albums.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    Task SearchAlbums(string[] ids, CancellationToken cancellationToken = default);
}
