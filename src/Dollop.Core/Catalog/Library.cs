using Jellyfin.Sdk;

namespace Dollop.Core.Catalog;

public interface ILibrary
{
    Task<Album> LookupAlbum(Guid id);
}

public class Library(JellyfinApiClient Jellyfin) : ILibrary
{
    public Task<Album> LookupAlbum(Guid id)
    {
        Jellyfin.Items.GetAsync(cfg =>
        {
            cfg.QueryParameters.Ids = [id];
        });

        throw new NotImplementedException();
    }
}
