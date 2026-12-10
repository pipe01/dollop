using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using Dollop.API;

namespace Dollop.Audio;

public class MediaCacheManager : IMediaCacheManager
{
    public bool TryFindExisting(Song song, [MaybeNullWhen(false)] out string path, [MaybeNullWhen(false)] out AudioFormat format)
    {
        var cacheKey = GetCacheKey(song);

        foreach (var file in Directory.EnumerateFiles(GetCacheFolder(), cacheKey + "-*"))
        {
            if (file.EndsWith(".part"))
                continue;

            var formatString = Path.GetFileName(file).Substring(cacheKey.Length + 1);

            if (!TryParseAudioFormat(formatString, out format))
            {
                File.Delete(file);
                continue;
            }

            path = file;
            return true;
        }

        path = null;
        format = null;
        return false;
    }

    public CachedMediaFile GetPathFor(Song song, AudioFormat format)
    {
        ArgumentNullException.ThrowIfNull(song);

        var cachePath = Path.Combine(GetCacheFolder(), GetCacheKey(song) + "-" + SerializeAudioFormat(format));

        return new(cachePath + ".part", cachePath);
    }

    private static string GetCacheKey(Song song)
        => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(song.Id))).ToLower();

    private static string GetCacheFolder()
    {
        var cacheFolder = Path.Combine(DollopPaths.Instance.CacheDir, "mediacache");
        Directory.CreateDirectory(cacheFolder);
        return cacheFolder;
    }

    private static string SerializeAudioFormat(AudioFormat format)
        => $"{format.Container}_{format.Codec}_{format.MaxSampleRate}";

    private static bool TryParseAudioFormat(string serialized, [MaybeNullWhen(false)] out AudioFormat audioFormat)
    {
        var parts = serialized.Split('_');
        if (parts.Length != 3
            || !Enum.TryParse<AudioContainer>(parts[0], out var container)
            || !Enum.TryParse<AudioCodec>(parts[1], out var codec)
            || !int.TryParse(parts[2], out var maxSampleRate))
        {
            audioFormat = null;
            return false;
        }

        audioFormat = new(container, codec, maxSampleRate);
        return true;
    }
}
