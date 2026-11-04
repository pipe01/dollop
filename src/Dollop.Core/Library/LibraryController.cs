using Dollop.Core.Desktop.RPC;

namespace Dollop.Core.Library;

internal class LibraryController(ILibrary Library) : IController
{
    public async Task Refresh()
    {
        await Library.Refresh();
    }
}
