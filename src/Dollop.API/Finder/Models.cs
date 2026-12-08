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

public record DownloadingItem(string Id, string Name, string AlbumId, string ArtistId, string Artist, string[]? StatusMessages, ImageSet Images, float Progress, string Stage, DownloadStatus Status);

public record FinderDetails(string Name, string? LinkToQueue);

public record FoundArtist(string Id, Guid MusicBrainzId, string? LibraryId, string Name, ImageSet Images, double? Completion, bool IsMonitored);
public record FoundAlbum(string Id, Guid MusicBrainzId, string? LibraryId, string Title, ImageSet Images, double? Completion, bool IsMonitored, string AlbumType, int ReleaseYear);

public record FinderLink(string Name, string Url);

public record FoundTrack(string Id, string Title, int MediumNumber, string TrackNumber, float? Duration, bool HasFile, bool IsExplicit, string? Quality);

public record FoundMedium(int Number, string? Name, string? Format);

public record FoundRelease(string Id, Guid MusicBrainzId, string Title, string? Disambiguation, string? Format, string? Status, int TrackCount, string[] Countries, string[] Labels, bool IsSelected);

public record FoundAlbumDetails(
    FoundAlbum Album,
    ShortArtist? Artist,
    string? Overview,
    string? Disambiguation,
    string? ReleaseDate,
    string[] SecondaryTypes,
    string[] Genres,
    double? Rating,
    int? RatingVotes,
    float? Duration,
    int TrackCount,
    int TrackFileCount,
    long SizeOnDisk,
    FinderLink[] Links,
    FoundMedium[] Media,
    FoundRelease[] Releases,
    FoundTrack[] Tracks,
    string? ExternalUrl
);
