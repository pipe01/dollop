using System.Text.Json;

namespace Dollop.Plugins.Finder.Lidarr;

public enum LidarrSearchType
{
    All,
    Artist,
    Album,
}

/// <summary>
/// Thin wrapper around the public Lidarr metadata server (https://api.lidarr.audio/api/v0.4).
/// Only the <c>/search</c> endpoint is covered.
/// </summary>
public class LidarrMetadataClient(HttpClient http, string baseUrl)
{
    // The server mixes casings so match case-insensitively.
    static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    readonly string _baseUrl = baseUrl.TrimEnd('/');

    /// <summary>
    /// Searches artists and/or albums. Each result holds exactly one of <see cref="LidarrSearchResult.Artist"/>
    /// or <see cref="LidarrSearchResult.Album"/>.
    /// </summary>
    public async Task<IReadOnlyList<LidarrSearchResult>> Search(
        string query,
        LidarrSearchType type = LidarrSearchType.All,
        CancellationToken cancellationToken = default)
    {
        var typeParam = type switch
        {
            LidarrSearchType.Artist => "artist",
            LidarrSearchType.Album => "album",
            _ => "all",
        };
        var url = $"{_baseUrl}/search?type={typeParam}&query={Uri.EscapeDataString(query)}";

        // type=all returns [{ score, artist, album }], while type=artist / type=album return the bare objects.
        return type switch
        {
            LidarrSearchType.Artist =>
                [.. (await Get<List<LidarrArtist>>(url, cancellationToken)).Select(a => new LidarrSearchResult(0, a, null))],
            LidarrSearchType.Album =>
                [.. (await Get<List<LidarrAlbum>>(url, cancellationToken)).Select(a => new LidarrSearchResult(0, null, a))],
            _ => await Get<List<LidarrSearchResult>>(url, cancellationToken),
        };
    }

    async Task<T> Get<T>(string url, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken)
            ?? throw new InvalidDataException($"Empty response from {url}");
    }
}

public static class LidarrImageExtensions
{
    public static LidarrImage? FindImage(this IReadOnlyList<LidarrImage>? images, string kind)
    {
        if (images == null) return null;
        return images.FirstOrDefault(img => img.CoverType.Equals(kind, StringComparison.InvariantCultureIgnoreCase));
    }
}

public record LidarrSearchResult(int Score, LidarrArtist? Artist, LidarrAlbum? Album);

public record LidarrArtist(
    string Id,
    string ArtistName,
    string? SortName,
    string? Disambiguation,
    string? Overview,
    string? Type,
    string? Status,
    IReadOnlyList<string>? ArtistAliases,
    IReadOnlyList<string>? Genres,
    IReadOnlyList<LidarrImage>? Images,
    IReadOnlyList<LidarrLink>? Links,
    LidarrRating? Rating,
    IReadOnlyList<LidarrArtistAlbum>? Albums);

/// <summary>Album summary embedded in an artist result.</summary>
public record LidarrArtistAlbum(
    string Id,
    string Title,
    string? Type,
    IReadOnlyList<string>? SecondaryTypes,
    IReadOnlyList<string>? ReleaseStatuses,
    string? ReleaseDate);

public record LidarrAlbum(
    string Id,
    string Title,
    string? Disambiguation,
    string? Overview,
    string? Type,
    IReadOnlyList<string>? SecondaryTypes,
    string? ReleaseDate,
    string? ArtistId,
    IReadOnlyList<string>? Aliases,
    IReadOnlyList<string>? Genres,
    IReadOnlyList<LidarrImage>? Images,
    IReadOnlyList<LidarrLink>? Links,
    LidarrRating? Rating,
    IReadOnlyList<LidarrArtist>? Artists,
    IReadOnlyList<LidarrRelease>? Releases);

public record LidarrRelease(
    string Id,
    string Title,
    string? Status,
    string? Disambiguation,
    string? ReleaseDate,
    int TrackCount,
    IReadOnlyList<string>? Country,
    IReadOnlyList<string>? Label,
    IReadOnlyList<LidarrMedium>? Media,
    IReadOnlyList<LidarrTrack>? Tracks);

public record LidarrMedium(int Position, string? Name, string? Format);

public record LidarrTrack(
    string Id,
    string? ArtistId,
    string? RecordingId,
    string TrackName,
    string? TrackNumber,
    int TrackPosition,
    int MediumNumber,
    long? DurationMs);

/// <param name="CoverType">e.g. Cover, Poster, Fanart, Logo, Banner.</param>
/// <param name="Url">Lidarr-cached copy of <paramref name="RemoteUrl"/>.</param>
public record LidarrImage(string CoverType, string Url, string? RemoteUrl);

public record LidarrLink(string Target, string Type);

public record LidarrRating(int Count, double? Value);
