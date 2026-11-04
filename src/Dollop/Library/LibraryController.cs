using Dollop.Desktop.RPC;

namespace Dollop.Library;

internal class LibraryController(ILibrary Library) : IController
{
    public async Task Refresh()
    {
        await Library.Refresh();
    }
}
