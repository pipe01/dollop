namespace Dollop.API.Finder;

/// <summary>
/// Identifies the kind of a <see cref="SearchResult"/>.
/// </summary>
public enum SearchResultKind
{
    /// <summary>
    /// An album.
    /// </summary>
    Album,

    /// <summary>
    /// An artist.
    /// </summary>
    Artist,

    /// <summary>
    /// A song.
    /// </summary>
    Song,
}

/// <summary>
/// Represents an album or artist returned by <see cref="IFinder.Search"/>.
/// </summary>
/// <param name="Kind">Whether the result is an album, a song or an artist.</param>
/// <param name="Id">The finder's ID of the item, or <see langword="null"/> if the finder doesn't track it yet.</param>
/// <param name="MusicBrainzId">The MusicBrainz ID.</param>
/// <param name="Name">The title of the album or the name of the artist.</param>
/// <param name="Artists">The names of the album or song's artists, or <see langword="null"/> for artists or if unknown.</param>
/// <param name="Images">The item's cover art or artist image.</param>
/// <param name="LibraryId">The ID of the matching item in the library, or <see langword="null"/> if it isn't in the library.</param>
/// <param name="Disambiguation">Text that tells the item apart from others with the same name, if any.</param>
public record SearchResult(SearchResultKind Kind, string? Id, Guid MusicBrainzId, string Name, string[]? Artists, ImageSet Images, string? LibraryId, string? Disambiguation);

/// <summary>
/// The health of a <see cref="DownloadingItem"/>.
/// </summary>
public enum DownloadStatus
{
    /// <summary>
    /// The download is progressing normally.
    /// </summary>
    Ok,

    /// <summary>
    /// The download has a problem that may need attention. See <see cref="DownloadingItem.StatusMessages"/>.
    /// </summary>
    Warning,

    /// <summary>
    /// The download has failed. See <see cref="DownloadingItem.StatusMessages"/>.
    /// </summary>
    Error,
}

/// <summary>
/// Represents an album in the finder's download queue.
/// </summary>
/// <param name="Id">The finder's ID of the queue item.</param>
/// <param name="Name">The title of the album being downloaded.</param>
/// <param name="AlbumId">The finder's ID of the album.</param>
/// <param name="ArtistId">The finder's ID of the album's artist.</param>
/// <param name="Artist">The name of the album's artist.</param>
/// <param name="StatusMessages">Lines describing problems with the download, or <see langword="null"/> if there are none.</param>
/// <param name="Images">The album's cover art.</param>
/// <param name="Progress">The fraction of the download that has completed, from 0 to 1.</param>
/// <param name="Stage">A human-readable description of the download's stage, e.g. "Downloading" or "Importing".</param>
/// <param name="Status">The health of the download.</param>
public record DownloadingItem(string Id, string Name, string AlbumId, string ArtistId, string Artist, string[]? StatusMessages, ImageSet Images, float Progress, string Stage, DownloadStatus Status);

/// <summary>
/// Represents information about a finder, returned by <see cref="IFinder.GetDetails"/>.
/// </summary>
/// <param name="Name">The display name of the finder, e.g. "Lidarr".</param>
/// <param name="LinkToQueue">A URL to the finder's own download queue page, or <see langword="null"/> if it has none.</param>
public record FinderDetails(string Name, string? LinkToQueue);

/// <summary>
/// Represents an artist tracked by the finder.
/// </summary>
/// <param name="Id">The finder's ID of the artist.</param>
/// <param name="MusicBrainzId">The MusicBrainz artist ID.</param>
/// <param name="LibraryId">The ID of the matching artist in the library, or <see langword="null"/> if it isn't in the library.</param>
/// <param name="Name">The name of the artist.</param>
/// <param name="Images">The artist's images.</param>
/// <param name="Completion">The fraction of the artist's tracks that have been downloaded, from 0 to 1, or <see langword="null"/> if unknown.</param>
/// <param name="IsMonitored">Whether the finder monitors the artist for new releases.</param>
public record FoundArtist(string Id, Guid MusicBrainzId, string? LibraryId, string Name, ImageSet Images, double? Completion, bool IsMonitored);

/// <summary>
/// Represents an album tracked by the finder.
/// </summary>
/// <param name="Id">The finder's ID of the album.</param>
/// <param name="MusicBrainzId">The MusicBrainz release group ID.</param>
/// <param name="LibraryId">The ID of the matching album in the library, or <see langword="null"/> if it isn't in the library.</param>
/// <param name="Title">The title of the album.</param>
/// <param name="Images">The album's cover art.</param>
/// <param name="Completion">The fraction of the album's tracks that have been downloaded, from 0 to 1, or <see langword="null"/> if unknown.</param>
/// <param name="IsMonitored">Whether the finder monitors the album, i.e. will look for and download it.</param>
/// <param name="AlbumType">The primary type of the album, e.g. "Album", "EP" or "Single".</param>
/// <param name="ReleaseYear">The year the album was released, or 0 if unknown.</param>
public record FoundAlbum(string Id, Guid MusicBrainzId, string? LibraryId, string Title, ImageSet Images, double? Completion, bool IsMonitored, string AlbumType, int ReleaseYear);

/// <summary>
/// Represents an external link related to an album, e.g. to a page on MusicBrainz or Discogs.
/// </summary>
/// <param name="Name">The display name of the link.</param>
/// <param name="Url">The URL of the link.</param>
public record FinderLink(string Name, string Url);

/// <summary>
/// Represents a track of an album tracked by the finder.
/// </summary>
/// <param name="Id">The finder's ID of the track.</param>
/// <param name="Title">The title of the track.</param>
/// <param name="MediumNumber">The number of the medium (e.g. disc) the track is on, starting at 1. See <see cref="FoundMedium.Number"/>.</param>
/// <param name="TrackNumber">The track's number as printed on the release, which may not be numeric, e.g. "A1" on vinyl.</param>
/// <param name="Duration">The duration of the track in seconds, or <see langword="null"/> if unknown.</param>
/// <param name="HasFile">Whether the track has been downloaded.</param>
/// <param name="IsExplicit">Whether the track is marked as explicit.</param>
/// <param name="Quality">The name of the downloaded file's quality, e.g. "FLAC", or <see langword="null"/> if there's no file.</param>
public record FoundTrack(string Id, string Title, int MediumNumber, string TrackNumber, float? Duration, bool HasFile, bool IsExplicit, string? Quality);

/// <summary>
/// Represents a medium of an album, e.g. a disc.
/// </summary>
/// <param name="Number">The number of the medium, starting at 1.</param>
/// <param name="Name">The name of the medium, if it has one.</param>
/// <param name="Format">The format of the medium, e.g. "CD" or "Digital Media", if known.</param>
public record FoundMedium(int Number, string? Name, string? Format);

/// <summary>
/// Represents a specific release of an album, e.g. a regional edition or a reissue.
/// </summary>
/// <param name="Id">The finder's ID of the release.</param>
/// <param name="MusicBrainzId">The MusicBrainz release ID, or <see cref="Guid.Empty"/> if unknown.</param>
/// <param name="Title">The title of the release.</param>
/// <param name="Disambiguation">Text that tells the release apart from others of the same album, if any.</param>
/// <param name="Format">The format of the release's media, e.g. "CD" or "2xVinyl", if known.</param>
/// <param name="Status">The MusicBrainz status of the release, e.g. "Official", if known.</param>
/// <param name="TrackCount">The number of tracks on the release.</param>
/// <param name="Countries">The countries the release was issued in.</param>
/// <param name="Labels">The labels that issued the release.</param>
/// <param name="IsSelected">Whether this is the release the finder will download.</param>
public record FoundRelease(string Id, Guid MusicBrainzId, string Title, string? Disambiguation, string? Format, string? Status, int TrackCount, string[] Countries, string[] Labels, bool IsSelected);

/// <summary>
/// Represents an album tracked by the finder along with its details, returned by <see cref="IFinder.GetAlbum"/>.
/// </summary>
/// <param name="Album">The album itself.</param>
/// <param name="Artist">The album's artist, using the finder's ID, or <see langword="null"/> if unknown.</param>
/// <param name="Overview">A description of the album, if any.</param>
/// <param name="Disambiguation">Text that tells the album apart from others with the same title, if any.</param>
/// <param name="ReleaseDate">The date the album was released in <c>yyyy-MM-dd</c> format, or <see langword="null"/> if unknown.</param>
/// <param name="SecondaryTypes">The album's secondary types, e.g. "Live" or "Compilation".</param>
/// <param name="Genres">The album's genres.</param>
/// <param name="Rating">The album's average rating, or <see langword="null"/> if it has no votes.</param>
/// <param name="RatingVotes">The number of votes behind <paramref name="Rating"/>, or <see langword="null"/> if there are none.</param>
/// <param name="Duration">The total duration of the album in seconds, or <see langword="null"/> if unknown.</param>
/// <param name="TrackCount">The total number of tracks on the album.</param>
/// <param name="TrackFileCount">The number of tracks that have been downloaded.</param>
/// <param name="SizeOnDisk">The total size of the downloaded files in bytes.</param>
/// <param name="Links">External links related to the album.</param>
/// <param name="Media">The media of the selected release, in order.</param>
/// <param name="Releases">The album's known releases. The one the finder will download has <see cref="FoundRelease.IsSelected"/> set.</param>
/// <param name="Tracks">The tracks of the selected release, ordered by medium and position.</param>
/// <param name="ExternalUrl">A URL to the album's page in the finder's own interface, if it has one.</param>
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
