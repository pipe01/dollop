using Dollop.API;
using Dollop.API.Finder;
using Lidarr.Client;
using Lidarr.Client.Models;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Finder.Lidarr;

class LidarrFinder(ILibrary Library, string BaseUrl, string ApiKey, LidarrClient Client, ILogger Logger) : IFinder
{
    public Task<FinderLinks> GetLinks(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new FinderLinks(
            Queue: $"{BaseUrl}/activity/queue"
        ));
    }

    public async Task<IReadOnlyList<SearchResult>> Search(string query, SearchResultKind? kind = null, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Searching for {Query}", query);

        var results = await Client.Api.V1.Search.GetAsync(cfg =>
        {
            cfg.QueryParameters.Term = query;
        }, cancellationToken);

        return [.. await Task.WhenAll(results!.Select(async r =>
        {
            return r switch
            {
                { Album: { } album } => new SearchResult(
                    SearchResultKind.Album,
                    album.Id?.ToString(),
                    Guid.Parse(album.ForeignAlbumId!),
                    album.Title!,
                    album.Artist is {} a ? [a.ArtistName!] : null,
                    new(
                        $"https://coverartarchive.org/release-group/{album.ForeignAlbumId}/front",
                        $"https://coverartarchive.org/release-group/{album.ForeignAlbumId}/front-250"
                    ),
                    await Library.Provider!.GetAlbumIdFromMbid(Guid.Parse(album.ForeignAlbumId!)),
                    album.Disambiguation
                ),
                { Artist: { } artist } => new SearchResult(
                    SearchResultKind.Artist,
                    artist.Id?.ToString(),
                    Guid.Parse(artist.ForeignArtistId!),
                    artist.ArtistName!,
                    null,
                    GetImages(artist),
                    await Library.Provider!.GetArtistIdFromMbid(Guid.Parse(artist.ForeignArtistId!)),
                    artist.Disambiguation
                ),
                _ => throw new InvalidOperationException($"Unexpected Lidarr search result: {r}"),
            };
        }))];
    }

    public async Task<PageWithTotal<FoundArtist>> GetAllArtists(int offset, int limit, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting all artists (offset {Offset}, limit {Limit})", offset, limit);

        var resp = await Client.Api.V1.Artist.GetAsync(cancellationToken: cancellationToken);
        var page = resp!.OrderBy(r => r.SortName).Skip(offset).Take(limit);
        var items = await Task.WhenAll(page.Select(ParseArtistResource));

        return new(items, resp!.Count);
    }

    private ImageSet GetImages(ArtistResource artist)
    {
        var cover = artist.Images?.FirstOrDefault();
        if (cover?.Url is { } u)
        {
            var file = Path.GetFileNameWithoutExtension(u);
            var ext = Path.GetExtension(u);

            var full = $"{BaseUrl.TrimEnd('/')}/api/v1/mediacover/artist/{artist.Id}/{file}{ext}?&apikey={Uri.EscapeDataString(ApiKey)}";
            var thumb = $"{BaseUrl.TrimEnd('/')}/api/v1/mediacover/artist/{artist.Id}/{file}-250{ext}?&apikey={Uri.EscapeDataString(ApiKey)}";
            return new(full, thumb);
        }

        return new(null, null);
    }

    private ImageSet GetImages(AlbumResource album)
    {
        var caa = $"https://coverartarchive.org/release-group/{album.ForeignAlbumId}/front";

        // Prefer Lidarr's local copy for the full image when it has one.
        var cover = album.Images?.FirstOrDefault(i => i.CoverType == MediaCoverTypes.Cover);
        var full = album.Id is > 0 && cover?.Extension is { } ext
            ? $"{BaseUrl.TrimEnd('/')}/api/v1/mediacover/album/{album.Id}/cover{ext}?apikey={Uri.EscapeDataString(ApiKey)}"
            : caa;

        return new(full, caa + "-250"); // Lidarr doesn't resize album covers
    }

    public async Task<PageWithTotal<DownloadingItem>> GetDownloadingItems(string[]? artistIds, int offset, int limit, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting downloading items (offset {Offset}, limit {Limit})", offset, limit);

        var results = await Client.Api.V1.Queue.GetAsync(cfg =>
        {
            cfg.QueryParameters.ArtistIds = artistIds?.Select(i => int.Parse(i) as int?).ToArray();
            cfg.QueryParameters.IncludeAlbum = true;
            cfg.QueryParameters.IncludeArtist = true;
            cfg.QueryParameters.Page = offset / limit + 1;
            cfg.QueryParameters.PageSize = limit;
        }, cancellationToken);

        var items = results!.Records!.Select(r => new DownloadingItem(
            Id: r.Id!.ToString()!,
            Name: r.Album!.Title!,
            Artist: r.Artist!.ArtistName!,
            Images: GetImages(r.Album!),
            StatusMessages: r.StatusMessages?.SelectMany(s => s.Messages!.Select(m => "- " + m).Prepend(s.Title!)).ToArray(),
            Progress: 1 - (float)(r.Sizeleft! / r.Size!),
            Stage: r.TrackedDownloadState switch
            {
                TrackedDownloadState.Downloading => "Downloading",
                TrackedDownloadState.DownloadFailed => "Download failed",
                TrackedDownloadState.DownloadFailedPending => "Download failed",
                TrackedDownloadState.ImportBlocked => "Import blocked",
                TrackedDownloadState.ImportPending => "Import pending",
                TrackedDownloadState.Importing => "Importing",
                TrackedDownloadState.ImportFailed => "Import failed",
                TrackedDownloadState.Imported => "Imported",
                TrackedDownloadState.Ignored => "Ignored",
                _ => "Unknown",
            },
            Status: r.TrackedDownloadStatus switch
            {
                TrackedDownloadStatus.Ok => DownloadStatus.Ok,
                TrackedDownloadStatus.Warning => DownloadStatus.Warning,
                TrackedDownloadStatus.Error => DownloadStatus.Error,
                _ => throw new InvalidOperationException($"Unexpected TrackedDownloadStatus: {r.TrackedDownloadStatus}"),
            }
        )).ToArray();

        return new(items, results.TotalRecords ?? items.Length);
    }

    public async Task<FoundArtist?> GetArtist(string id, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting artist {Id}", id);

        var resp = await Client.Api.V1.Artist[int.Parse(id)].GetAsync(cancellationToken: cancellationToken);

        return await ParseArtistResource(resp!);
    }

    private async Task<FoundArtist> ParseArtistResource(ArtistResource artist)
    {
        var libraryId = await Library.Provider!.GetArtistIdFromMbid(Guid.Parse(artist.ForeignArtistId!));

        return new FoundArtist(
            artist.Id.ToString()!,
            Guid.Parse(artist.ForeignArtistId!),
            libraryId,
            artist.ArtistName!,
            GetImages(artist),
            artist.Statistics?.PercentOfTracks / 100,
            artist.Monitored!.Value
        );
    }

    private async Task<FoundAlbum> ParseAlbumResource(AlbumResource album)
    {
        var libraryId = await Library.Provider!.GetAlbumIdFromMbid(Guid.Parse(album.ForeignAlbumId!));

        return new FoundAlbum(
            album.Id.ToString()!,
            Guid.Parse(album.ForeignAlbumId!),
            libraryId,
            album.Title!,
            GetImages(album),
            album.Statistics?.PercentOfTracks / 100,
            album.Monitored!.Value,
            album.AlbumType!,
            album.ReleaseDate!.Value.Year
        );
    }

    public async Task<PageWithTotal<FoundAlbum>> GetArtistAlbums(string artistId, int offset, int limit, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting albums for artist {ArtistId} (offset {Offset}, limit {Limit})", artistId, offset, limit);

        var results = await Client.Api.V1.Album.GetAsync(cfg =>
        {
            cfg.QueryParameters.ArtistId = int.Parse(artistId);
            cfg.QueryParameters.IncludeAllArtistAlbums = true;
        }, cancellationToken);
        var page = results!.OrderByDescending(r => r.ReleaseDate).Skip(offset).Take(limit);
        var items = await Task.WhenAll(page.Select(ParseAlbumResource).ToArray());

        return new(items, results!.Count);
    }

    public async Task SetAlbumsMonitored(string[] ids, bool monitored, CancellationToken cancellationToken = default)
    {
        await Client.Api.V1.Album.Monitor.PutAsync(new()
        {
            AlbumIds = [.. ids.Select(id => int.Parse(id) as int?)],
            Monitored = monitored,
        }, cancellationToken: cancellationToken);
    }

    public async Task<FoundAlbum?> GetAlbum(string id, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting album {Id}", id);

        var resp = await Client.Api.V1.Album[id].GetAsync(cancellationToken: cancellationToken);

        return await ParseAlbumResource(resp!);
    }
}
