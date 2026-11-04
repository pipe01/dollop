using Dollop.Core.Library;

namespace Dollop.Plugins.Jellyfin;

public class JellyfinLibraryProvider : ILibraryProvider
{
    public string ID => "jellyfin";
    public string Name => "Jellyfin";

    public async IAsyncEnumerable<Album> GetAllAlbums()
    {
        yield break;
    }

    public async IAsyncEnumerable<Song> GetAllSongs()
    {
        yield break;
    }
}
