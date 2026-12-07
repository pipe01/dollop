using Dollop.API;
using Dollop.API.Finder;
using Dollop.Plugins.Interface.Desktop.RPC;

namespace Dollop.Plugins.Interface.Desktop.Controllers;

public class FinderController(IConnectionManager<IFinder> FinderManager) : IController
{
    public bool IsConnected() => FinderManager.Current != null;

    public Task<FinderLinks> GetLinks(CancellationToken cancellationToken = default)
        => FinderManager.Current!.GetLinks(cancellationToken);

    public Task<IReadOnlyList<SearchResult>> Search(string query, SearchResultKind? kind = null, CancellationToken cancellationToken = default)
        => FinderManager.Current!.Search(query, kind, cancellationToken);

    public Task<PageWithTotal<FoundArtist>> GetAllArtists(int offset, int limit, CancellationToken cancellationToken = default)
        => FinderManager.Current!.GetAllArtists(offset, limit, cancellationToken);

    public Task<FoundArtist?> GetArtist(Guid mbId, CancellationToken cancellationToken = default)
        => FinderManager.Current!.GetArtist(mbId, cancellationToken);

    public Task<PageWithTotal<DownloadingItem>> GetDownloadingItems(int offset, int limit, CancellationToken cancellationToken = default)
        => FinderManager.Current!.GetDownloadingItems(offset, limit, cancellationToken);
}
