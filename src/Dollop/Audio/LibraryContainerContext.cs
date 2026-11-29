using Dollop.API;

namespace Dollop.Audio;

class LibraryContainerContext : ISongContext
{
    private const int PageSize = 100;

    public string ContainerId { get; }
    private readonly ILibrary Library;

    private readonly SemaphoreSlim Lock = new(1, 1);

    private int CurrentPage;
    private Song[] PageItems;

    public int Count { get; }

    private LibraryContainerContext(string containerId, ILibrary library, int totalCount, int currentPage, Song[] pageItems)
    {
        ContainerId = containerId;
        Library = library;
        Count = totalCount;
        CurrentPage = currentPage;
        PageItems = pageItems;
    }

    public static async Task<LibraryContainerContext> Create(string containerId, ILibrary library, int initialLoadIndex = 0, CancellationToken cancellationToken = default)
    {
        int initialPage = initialLoadIndex / PageSize;
        var page = await library.GetContainerSongs(containerId, initialPage * PageSize, PageSize, cancellationToken);

        return new(containerId, library, page.Total, initialPage, page.Page);
    }

    public async Task<Song> Get(int index, CancellationToken cancellationToken = default)
    {
        int wantPage = index / PageSize;

        await Lock.WaitAsync(cancellationToken);
        try
        {
            if (wantPage != CurrentPage)
            {
                var result = await Library.GetContainerSongs(ContainerId, wantPage * PageSize, PageSize, cancellationToken);

                CurrentPage = wantPage;
                PageItems = result.Page;
            }

            return PageItems[index - wantPage * PageSize];
        }
        finally
        {
            Lock.Release();
        }
    }
}
