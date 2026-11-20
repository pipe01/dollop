namespace Dollop.API;

public record Album(string Id, Guid MBReleaseGroupID, string Title, string[] Artists, int Year, float TotalSeconds, int SongCount);
public record Song(string Id, Guid MBTrackID, string Title, string[] Artists, string AlbumID, float Duration);
public record Playlist(string Id, string Title, float TotalSeconds, int SongCount, string? Overview);
public record PlaylistItem(Song Song, string ItemID);
