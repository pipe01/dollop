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

    public Task<FoundArtist?> GetArtist(string id, CancellationToken cancellationToken = default)
        => FinderManager.Current!.GetArtist(id, cancellationToken);

    public Task<FoundAlbum?> GetAlbum(string id, CancellationToken cancellationToken = default)
        => FinderManager.Current!.GetAlbum(id, cancellationToken);

    public Task<PageWithTotal<DownloadingItem>> GetDownloadingItems(string[]? artistIds, int offset, int limit, CancellationToken cancellationToken = default)
        => FinderManager.Current!.GetDownloadingItems(artistIds, offset, limit, cancellationToken);

    public Task<PageWithTotal<FoundAlbum>> GetArtistAlbums(string artistId, int offset, int limit, CancellationToken cancellationToken = default)
        => FinderManager.Current!.GetArtistAlbums(artistId, offset, limit, cancellationToken);

    public Task SetAlbumsMonitored(string[] ids, bool monitored, CancellationToken cancellationToken = default)
        => FinderManager.Current!.SetAlbumsMonitored(ids, monitored, cancellationToken);
}
