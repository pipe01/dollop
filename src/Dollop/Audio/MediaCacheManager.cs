using System.Security.Cryptography;
using System.Text;
using Dollop.API;

namespace Dollop.Audio;

public class MediaCacheManager : IMediaCacheManager
{
    public CachedMediaFile GetPathFor(Song song)
    {
        ArgumentNullException.ThrowIfNull(song);

        var cacheKey = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(song.Id))).ToLower();
        var cacheFolder = Path.Combine(DollopPaths.CacheDir, "mediacache");
        Directory.CreateDirectory(cacheFolder);

        var cachePath = Path.Combine(cacheFolder, cacheKey);
        return new(cachePath + ".part", cachePath);
    }
}
