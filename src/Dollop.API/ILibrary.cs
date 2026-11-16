using System;

namespace Dollop.API;

public interface ILibrary
{
    IReadOnlyCollection<Album> AllAlbums { get; }
    IReadOnlyCollection<Song> AllSongs { get; }
    IReadOnlyCollection<Playlist> AllPlaylists { get; }

    ILibraryProvider? Provider { get; set; }

    Task Reload(CancellationToken cancellationToken = default);
    Task WaitForLoad(CancellationToken cancellationToken = default);

    Task<Album?> LookupAlbum(string id, CancellationToken cancellationToken = default);
    Task<Song?> LookupSong(string id, CancellationToken cancellationToken = default);
    Task<Playlist?> LookupPlaylist(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Song>> GetContainerSongs(string containerID, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlaylistItem>> GetPlaylistItems(string playlistID, CancellationToken cancellationToken = default);

    Task DeletePlaylists(IEnumerable<string> ids, CancellationToken cancellationToken = default);
}
