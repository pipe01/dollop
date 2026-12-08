namespace Dollop.API.Finder;

public enum SearchResultKind
{
    Album,
    Artist,
}

public record SearchResult(SearchResultKind Kind, string? Id, Guid MusicBrainzId, string Name, string[]? Artists, ImageSet Images, string? LibraryId, string? Disambiguation);

public enum DownloadStatus
{
    Ok,
    Warning,
    Error,
}

public record DownloadingItem(string Id, string Name, string Artist, string[]? StatusMessages, ImageSet Images, float Progress, string Stage, DownloadStatus Status);

public record FinderLinks(string? Queue);

public record FoundArtist(string Id, Guid MusicBrainzId, string? LibraryId, string Name, ImageSet Images, double? Completion, bool IsMonitored);
public record FoundAlbum(string Id, Guid MusicBrainzId, string? LibraryId, string Title, ImageSet Images, double? Completion, bool IsMonitored, string AlbumType, int ReleaseYear);
