namespace Dollop.Core.Library;

public record Album(Guid JellyfinID, Guid MBReleaseGroupID, string Title, string[] Artists, int Year, float TotalSeconds, int SongCount);
public record Song(Guid JellyfinID, Guid MBTrackID, string Title, string[] Artists, string AlbumID, float Duration, string? PlaylistItemID, Dictionary<string, string> ProviderIDs);
