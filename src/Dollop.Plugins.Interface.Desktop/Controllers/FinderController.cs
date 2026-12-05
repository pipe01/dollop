using Dollop.API.Finder;
using Dollop.Plugins.Interface.Desktop.RPC;

namespace Dollop.Plugins.Interface.Desktop.Controllers;

public class FinderController(IFinder Finder) : IController
{
    public Task<IReadOnlyList<FoundItem>> Search(string query, FoundItemKind? kind = null, CancellationToken cancellationToken = default)
        => Finder.Search(query, kind, cancellationToken);
}
