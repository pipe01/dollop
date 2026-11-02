
namespace Dollop.Core.Library;

public record Album(Guid ID, string Title, string[] Artists, string? ImageTag, int Year, float TotalSeconds, int SongCount);
public record Song(Guid ID, string Title, string[] Artists, string AlbumID, float Duration, string? PlaylistItemID, Dictionary<string, string> ProviderIDs);
