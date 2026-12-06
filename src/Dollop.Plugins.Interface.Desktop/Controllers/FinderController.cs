using Dollop.API;
using Dollop.API.Finder;
using Dollop.Plugins.Interface.Desktop.RPC;

namespace Dollop.Plugins.Interface.Desktop.Controllers;

public class FinderController(IConnectionManager<IFinder> FinderManager) : IController
{
    public bool IsConnected() => FinderManager.Current != null;

    public Task<IReadOnlyList<FoundItem>> Search(string query, FoundItemKind? kind = null, CancellationToken cancellationToken = default)
        => FinderManager.Current!.Search(query, kind, cancellationToken);

    public Task<PageWithTotal<FoundItem>> GetSidebarItems(int offset, int limit, CancellationToken cancellationToken = default)
        => FinderManager.Current!.GetSidebarItems(offset, limit, cancellationToken);
}
