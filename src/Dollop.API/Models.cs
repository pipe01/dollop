namespace Dollop.API;

/// <summary>
/// Represents a set of images for a library item, including a full-size image and a thumbnail.
/// </summary>
/// <param name="Full">A URL that points to the full-size representation of the image.</param>
/// <param name="Thumbnail">A URL that points to a small representation of the image, ideally around 64x64px.</param>
public record ImageSet(string? Full, string? Thumbnail);

/// <summary>
/// Represents an artist as an id-name pair.
/// </summary>
/// <param name="Id">The ID of the artist.</param>
/// <param name="Name">The name of the artist.</param>
public record ShortArtist(string Id, string Name);

/// <summary>
/// Represents an album in the library.
/// </summary>
/// <param name="Id">The ID of the album within its library.</param>
/// <param name="MBReleaseGroupID">The MusicBrainz release group ID.</param>
/// <param name="Title">The title of the album.</param>
/// <param name="Artists">The artists of the album.</param>
/// <param name="Year">The year the album was released.</param>
/// <param name="TotalSeconds">The total duration of the album in seconds.</param>
/// <param name="SongCount">The number of songs in the album.</param>
/// <param name="PrimaryImage">The primary image for the album.</param>
/// <param name="ShareUrl">A URL that can be shared to link to the album.</param>
public record Album(string Id, Guid MBReleaseGroupID, string Title, ShortArtist[] Artists, int Year, float TotalSeconds, int SongCount, ImageSet PrimaryImage, string? ShareUrl);

/// <summary>
/// Represents a song in the library.
/// </summary>
/// <param name="Id">The ID of the song within its library.</param>
/// <param name="MBTrackID">The MusicBrainz track ID.</param>
/// <param name="Title">The title of the song.</param>
/// <param name="Artists">The artists of the song.</param>
/// <param name="AlbumID">The ID of the album to which the song belongs.</param>
/// <param name="Duration">The duration of the song in seconds.</param>
/// <param name="PrimaryImage">The primary image for the song.</param>
/// <param name="IndexInAlbum">The index of the song within its album, starting from 0.</param>
/// <param name="ShareUrl">A URL that can be shared to link to the song.</param>
public record Song(string Id, Guid MBTrackID, string Title, ShortArtist[] Artists, string AlbumID, float Duration, ImageSet PrimaryImage, int IndexInAlbum, string? ShareUrl);

/// <summary>
/// Represents a playlist in the library.
/// </summary>
/// <param name="Id">The ID of the playlist within its library.</param>
/// <param name="Title">The title of the playlist.</param>
/// <param name="TotalSeconds">The total duration of the playlist in seconds.</param>
/// <param name="SongCount">The number of songs in the playlist.</param>
/// <param name="Overview">A brief user-editable overview of the playlist.</param>
/// <param name="PrimaryImage">The primary image for the playlist.</param>
/// <param name="ShareUrl">A URL that can be shared to link to the playlist.</param>
public record Playlist(string Id, string Title, float TotalSeconds, int SongCount, string? Overview, ImageSet PrimaryImage, string? ShareUrl);

/// <summary>
/// Represents an artist in the library.
/// </summary>
/// <param name="Id">The ID of the artist within its library.</param>
/// <param name="MBArtistID">The MusicBrainz artist ID.</param>
/// <param name="Name">The name of the artist.</param>
/// <param name="PrimaryImage">The primary image of the artist.</param>
/// <param name="ShareUrl">A URL that can be shared to link to the artist.</param>
public record Artist(string Id, Guid MBArtistID, string Name, ImageSet PrimaryImage, string? ShareUrl);

/// <summary>
/// Represents an item in a playlist, which consists of a song and its associated item ID.
/// This can be useful for libraries whose playlists don't directly store songs, for example to allow repeat entries.
/// </summary>
/// <param name="Song">The song that this item represents.</param>
/// <param name="ItemID">The ID of the item in the playlist.</param>
public record PlaylistItem(Song Song, string ItemID);

/// <summary>
/// Represents a library item, which can be an album, song, or playlist.
/// </summary>
public readonly union LibraryItem(Album, Song, Playlist, Artist);

/// <summary>
/// Identifies the kind of a <see cref="LibraryItem"/>.
/// </summary>
public enum LibraryItemKind
{
    /// <summary>
    /// An <see cref="API.Album"/>.
    /// </summary>
    Album,

    /// <summary>
    /// A <see cref="API.Song"/>.
    /// </summary>
    Song,

    /// <summary>
    /// A <see cref="API.Playlist"/>.
    /// </summary>
    Playlist,

    /// <summary>
    /// An <see cref="API.Artist"/>.
    /// </summary>
    Artist,
}

/// <summary>
/// Represents a page of items along with the total number of items available.
/// </summary>
/// <typeparam name="T">The type of items in the page.</typeparam>
/// <param name="Page">The items in the page.</param>
/// <param name="Total">The total number of items available.</param>
public record PageWithTotal<T>(T[] Page, int Total);

/// <summary>
/// Represents a song along with its play count.
/// </summary>
/// <param name="Song">The song.</param>
/// <param name="PlayCount">The number of times the song has been played.</param>
public record SongWithPlayCount(Song Song, int PlayCount);

/// <summary>
/// Represents the lyrics of a song, optionally synchronized to its audio.
/// </summary>
/// <param name="Lines">The lines of the lyrics, in order.</param>
/// <param name="Timestamps">
/// The time at which each line starts, in seconds from the beginning of the song, or <see langword="null"/> if the lyrics are not synchronized.
/// If not null, it has the same length as <paramref name="Lines"/>, and each timestamp corresponds to the line at the same index.
/// </param>
public record Lyrics(string[] Lines, float[]? Timestamps);
