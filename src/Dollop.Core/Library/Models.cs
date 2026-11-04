namespace Dollop.Core.Library;

public record Album(Guid LibraryID, Guid MBReleaseGroupID, string Title, string[] Artists, int Year, float TotalSeconds, int SongCount);
public record Song(Guid LibraryID, Guid MBTrackID, string Title, string[] Artists, string AlbumID, float Duration, string? PlaylistItemID);
