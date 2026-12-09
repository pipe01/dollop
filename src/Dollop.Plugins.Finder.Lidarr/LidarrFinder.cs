using Dollop.API;
using Dollop.API.Finder;
using Lidarr.Client;
using Lidarr.Client.Models;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Finder.Lidarr;

class LidarrFinder(ILibrary Library, string BaseUrl, string ApiKey, LidarrClient Client, ILogger Logger) : IFinder
{
    private static readonly HttpClient Http = new();

    public Task<FinderDetails> GetDetails(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new FinderDetails(
            Name: "Lidarr",
            LinkToQueue: $"{BaseUrl}/activity/queue"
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

        await Client.Api.V1.Command.PostAsync(new()
        {
            Name = "RefreshMonitoredDownloads",
        }, cancellationToken: cancellationToken);

        // Wait for Lidarr to fetch status from the downloader
        await Task.Delay(200, cancellationToken);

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
            AlbumId: r.Album!.Id!.ToString()!,
            ArtistId: r.ArtistId!.ToString()!,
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
            album.ReleaseDate?.Year ?? 0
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

    public async Task<FoundAlbumDetails?> GetAlbum(string id, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting album {Id}", id);

        var albumId = int.Parse(id);

        var albumTask = Client.Api.V1.Album[id].GetAsync(cancellationToken: cancellationToken);
        var tracksTask = Client.Api.V1.Track.GetAsync(cfg => cfg.QueryParameters.AlbumId = albumId, cancellationToken);
        var filesTask = Client.Api.V1.Trackfile.GetAsync(cfg => cfg.QueryParameters.AlbumId = [albumId], cancellationToken);
        await Task.WhenAll(albumTask, tracksTask, filesTask);

        var album = albumTask.Result;
        if (album == null)
            return null;

        var qualities = (filesTask.Result ?? [])
            .Where(f => f.Id != null)
            .ToDictionary(f => f.Id!.Value, f => f.Quality?.Quality?.Name);

        var tracks = (tracksTask.Result ?? [])
            .OrderBy(t => t.MediumNumber)
            .ThenBy(t => t.AbsoluteTrackNumber)
            .Select(t => new FoundTrack(
                Id: t.Id.ToString()!,
                Title: t.Title ?? "",
                MediumNumber: t.MediumNumber ?? 1,
                TrackNumber: t.TrackNumber ?? t.AbsoluteTrackNumber?.ToString() ?? "",
                Duration: t.Duration is > 0 ? t.Duration.Value / 1000f : null,
                HasFile: t.HasFile ?? false,
                IsExplicit: t.Explicit ?? false,
                Quality: t.TrackFileId is { } fid && qualities.TryGetValue(fid, out var q) ? q : null
            ))
            .ToArray();

        var artist = album.Artist is { } a
            ? new ShortArtist(a.Id?.ToString() ?? album.ArtistId.ToString()!, a.ArtistName!)
            : null;

        return new FoundAlbumDetails(
            Album: await ParseAlbumResource(album),
            Artist: artist,
            Overview: string.IsNullOrWhiteSpace(album.Overview) ? null : album.Overview.Trim(),
            Disambiguation: string.IsNullOrWhiteSpace(album.Disambiguation) ? null : album.Disambiguation,
            ReleaseDate: album.ReleaseDate?.ToString("yyyy-MM-dd"),
            SecondaryTypes: [.. album.SecondaryTypes ?? []],
            Genres: [.. album.Genres ?? []],
            Rating: album.Ratings?.Votes is > 0 ? album.Ratings.Value : null,
            RatingVotes: album.Ratings?.Votes is > 0 ? album.Ratings.Votes : null,
            Duration: album.Duration is > 0 ? album.Duration.Value / 1000f : null,
            TrackCount: album.Statistics?.TotalTrackCount ?? tracks.Length,
            TrackFileCount: album.Statistics?.TrackFileCount ?? tracks.Count(t => t.HasFile),
            SizeOnDisk: album.Statistics?.SizeOnDisk ?? 0,
            Links: [.. (album.Links ?? [])
                .Where(l => !string.IsNullOrEmpty(l.Url))
                .Select(l => new FinderLink(l.Name ?? new Uri(l.Url!).Host, l.Url!))],
            Media: [.. (album.Media ?? [])
                .OrderBy(m => m.MediumNumber)
                .Select(m => new FoundMedium(m.MediumNumber ?? 1, string.IsNullOrWhiteSpace(m.MediumName) ? null : m.MediumName, m.MediumFormat))],
            Releases: [.. (album.Releases ?? [])
                .OrderByDescending(r => r.Monitored ?? false)
                .ThenBy(r => r.Title)
                .Select(r => new FoundRelease(
                    Id: r.Id.ToString()!,
                    MusicBrainzId: Guid.TryParse(r.ForeignReleaseId, out var mbid) ? mbid : Guid.Empty,
                    Title: r.Title ?? album.Title!,
                    Disambiguation: string.IsNullOrWhiteSpace(r.Disambiguation) ? null : r.Disambiguation,
                    Format: r.Format,
                    Status: r.Status,
                    TrackCount: r.TrackCount ?? 0,
                    Countries: [.. r.Country ?? []],
                    Labels: [.. r.Label ?? []],
                    IsSelected: r.Monitored ?? false
                ))],
            Tracks: tracks,
            ExternalUrl: $"{BaseUrl}/album/{album.ForeignAlbumId}"
        );
    }

    public async Task SearchAlbums(string[] ids, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Searching for albums {Ids}", ids);

        // The generated Command model doesn't have the albumIds field, so we post the JSON ourselves.
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/api/v1/command")
        {
            Content = JsonContent.Create(new { name = "AlbumSearch", albumIds = ids.Select(int.Parse).ToArray() }),
        };
        req.Headers.Add("X-Api-Key", ApiKey);

        using var resp = await Http.SendAsync(req, cancellationToken);
        resp.EnsureSuccessStatusCode();
    }
}
