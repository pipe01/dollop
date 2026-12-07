namespace Dollop.API.Finder;

public interface IFinder
{
    Task<FinderLinks> GetLinks(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SearchResult>> Search(string query, SearchResultKind? kind = null, CancellationToken cancellationToken = default);

    Task<PageWithTotal<FoundArtist>> GetAllArtists(int offset, int limit, CancellationToken cancellationToken = default);

    Task<FoundArtist?> GetArtist(Guid mbId, CancellationToken cancellationToken = default);

    Task<PageWithTotal<FoundAlbum>> GetArtistAlbums(string artistId, int offset, int limit, CancellationToken cancellationToken = default);

    Task<PageWithTotal<DownloadingItem>> GetDownloadingItems(int offset, int limit, CancellationToken cancellationToken = default);
}
