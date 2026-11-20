namespace Dollop.API;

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
public record Album(string Id, Guid MBReleaseGroupID, string Title, string[] Artists, int Year, float TotalSeconds, int SongCount);

/// <summary>
/// Represents a song in the library.
/// </summary>
/// <param name="Id">The ID of the song within its library.</param>
/// <param name="MBTrackID">The MusicBrainz track ID.</param>
/// <param name="Title">The title of the song.</param>
/// <param name="Artists">The artists of the song.</param>
/// <param name="AlbumID">The ID of the album to which the song belongs.</param>
/// <param name="Duration">The duration of the song in seconds.</param>
public record Song(string Id, Guid MBTrackID, string Title, string[] Artists, string AlbumID, float Duration);

/// <summary>
/// Represents a playlist in the library.
/// </summary>
/// <param name="Id">The ID of the playlist within its library.</param>
/// <param name="Title">The title of the playlist.</param>
/// <param name="TotalSeconds">The total duration of the playlist in seconds.</param>
/// <param name="SongCount">The number of songs in the playlist.</param>
/// <param name="Overview">A brief user-editable overview of the playlist.</param>
public record Playlist(string Id, string Title, float TotalSeconds, int SongCount, string? Overview);

/// <summary>
/// Represents an item in a playlist, which consists of a song and its associated item ID.
/// This can be useful for libraries whose playlists don't directly store songs, for example to allow repeat entries.
/// </summary>
/// <param name="Song">The song that this item represents.</param>
/// <param name="ItemID">The ID of the item in the playlist.</param>
public record PlaylistItem(Song Song, string ItemID);
