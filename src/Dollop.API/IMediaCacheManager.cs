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
    bool TryFindExisting(Song song, [MaybeNullWhen(false)] out string path, [MaybeNullWhen(false)] out AudioFormat format);

    /// <summary>
    /// Gets the paths used to cache a song's media.
    /// </summary>
    /// <remarks>
    /// The returned paths aren't guaranteed to exist. The song is only fully cached if a file exists at <see cref="CachedMediaFile.FinalPath"/>.
    /// </remarks>
    /// <param name="song">The song to get the cache paths for.</param>
    /// <returns>The paths of the partial and final cache files for the song.</returns>
    CachedMediaFile GetPathFor(Song song, AudioFormat format);
}
