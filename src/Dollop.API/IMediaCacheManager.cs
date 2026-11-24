using System.Diagnostics.CodeAnalysis;

namespace Dollop.API;

/// <summary>
/// Represents the locations on disk used to cache a media file.
/// </summary>
/// <param name="PartPath">The path the media is written to while it's still being downloaded.</param>
/// <param name="FinalPath">The path the media is moved to once it has been completely downloaded.</param>
public record CachedMediaFile(string PartPath, string FinalPath);

/// <summary>
/// Determines where media files are cached on disk.
/// </summary>
public interface IMediaCacheManager
{
    /// <summary>
    /// Tries to find an already cached media file for a song, regardless of its format.
    /// Files that are still being downloaded are not considered.
    /// </summary>
    /// <param name="song">The song to find a cached file for.</param>
    /// <param name="path">The path of the cached file, or <c>null</c> if the song isn't cached.</param>
    /// <param name="format">The audio format of the cached file, or <c>null</c> if the song isn't cached.</param>
    /// <returns><c>true</c> if a cached file was found, <c>false</c> otherwise.</returns>
    bool TryFindExisting(Song song, [MaybeNullWhen(false)] out string path, [MaybeNullWhen(false)] out AudioFormat format);

    /// <summary>
    /// Gets the paths used to cache a song's media.
    /// </summary>
    /// <remarks>
    /// The returned paths aren't guaranteed to exist. The song is only fully cached if a file exists at <see cref="CachedMediaFile.FinalPath"/>.
    /// </remarks>
    /// <param name="song">The song to get the cache paths for.</param>
    /// <param name="format">The audio format of the media that will be cached.</param>
    /// <returns>The paths of the partial and final cache files for the song.</returns>
    CachedMediaFile GetPathFor(Song song, AudioFormat format);
}
