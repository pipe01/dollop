namespace Dollop.Library;

public record Album(string LibraryID, Guid MBReleaseGroupID, string Title, string[] Artists, int Year, float TotalSeconds, int SongCount);
public record Song(string LibraryID, Guid MBTrackID, string Title, string[] Artists, string AlbumID, float Duration, string? PlaylistItemID);
public record Playlist(string LibraryID, string Title, float TotalSeconds, int SongCount, string? Overview);
