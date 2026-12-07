namespace Dollop.API.Finder;

public interface IFinder
{
    Task<FinderLinks> GetLinks(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FoundItem>> Search(string query, FoundItemKind? kind = null, CancellationToken cancellationToken = default);

    Task<PageWithTotal<FoundItem>> GetSidebarItems(int offset, int limit, CancellationToken cancellationToken = default);

    Task<PageWithTotal<DownloadingItem>> GetDownloadingItems(int offset, int limit, CancellationToken cancellationToken = default);

    Task<FoundItem?> GetArtist(Guid mbId, CancellationToken cancellationToken = default);
}
