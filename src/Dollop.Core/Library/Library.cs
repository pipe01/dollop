namespace Dollop.Core.Library;

public interface ILibrary
{
    Task Refresh();
    Task<Album> LookupAlbum(Guid id);
}

internal class Library : ILibrary
{
    private readonly Dictionary<Guid, Album> Albums = [];

    public async Task Refresh()
    {
        throw new NotImplementedException();
    }

    public async Task<Album> LookupAlbum(Guid id)
    {
        throw new NotImplementedException();
    }
}
