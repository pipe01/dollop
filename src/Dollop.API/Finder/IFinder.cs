namespace Dollop.API.Finder;

public interface IFinder
{
    Task<FinderDetails> GetDetails(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SearchResult>> Search(string query, SearchResultKind? kind = null, CancellationToken cancellationToken = default);

    Task<PageWithTotal<FoundArtist>> GetAllArtists(int offset, int limit, CancellationToken cancellationToken = default);

    Task<FoundArtist?> GetArtist(string id, CancellationToken cancellationToken = default);

    Task<FoundAlbumDetails?> GetAlbum(string id, CancellationToken cancellationToken = default);

    Task<PageWithTotal<FoundAlbum>> GetArtistAlbums(string artistId, int offset, int limit, CancellationToken cancellationToken = default);

    Task<PageWithTotal<DownloadingItem>> GetDownloadingItems(string[]? artistIds, int offset, int limit, CancellationToken cancellationToken = default);

    Task SetAlbumsMonitored(string[] ids, bool monitored, CancellationToken cancellationToken = default);

    Task SearchAlbums(string[] ids, CancellationToken cancellationToken = default);
}
