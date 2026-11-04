namespace Dollop.Core.Library;

public interface ILibraryProvider
{
    string ID { get; }
    string Name { get; }

    IAsyncEnumerable<Album> GetAllAlbums();
    IAsyncEnumerable<Song> GetAllSongs();
}
