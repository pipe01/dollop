using System.Diagnostics;
using Dollop.API;
using Dollop.API.Finder;
using Lidarr.Client;
using Lidarr.Client.Models;

namespace Dollop.Plugins.Finder.Lidarr;

class LidarrFinder(ILibrary Library, string BaseUrl, string ApiKey, LidarrClient Client) : IFinder
{
    public async Task<IReadOnlyList<FoundItem>> Search(string query, FoundItemKind? kind = null, CancellationToken cancellationToken = default)
    {
        var results = await Client.Api.V1.Search.GetAsync(cfg =>
        {
            cfg.QueryParameters.Term = query;
        }, cancellationToken);

        return [.. await Task.WhenAll(results.Select(async r =>
        {
            return r switch
            {
                { Album: { } album } => new FoundItem(
                    FoundItemKind.Album,
                    album.ForeignAlbumId!,
                    album.Title,
                    album.Artist is {} a ? [a.ArtistName] : null,
                    new(
                        $"https://coverartarchive.org/release-group/{album.ForeignAlbumId}/front",
                        $"https://coverartarchive.org/release-group/{album.ForeignAlbumId}/front-250"
                    ),
                    await Library.Provider!.GetAlbumIdFromMbid(Guid.Parse(album.ForeignAlbumId!))
                ),
                { Artist: { } artist } => new FoundItem(
                    FoundItemKind.Artist,
                    artist.ForeignArtistId!,
                    artist.ArtistName,
                    null,
                    GetImages(artist),
                    await Library.Provider!.GetArtistIdFromMbid(Guid.Parse(artist.ForeignArtistId!))
                ),
                _ => throw new InvalidOperationException($"Unexpected Lidarr search result: {r}"),
            };
        }))];
    }

    public async Task<PageWithTotal<FoundItem>> GetSidebarItems(int offset, int limit, CancellationToken cancellationToken = default)
    {
        var resp = await Client.Api.V1.Artist.GetAsync(cancellationToken: cancellationToken);
        var items = resp!.Select(r =>
        {
            return new FoundItem(FoundItemKind.Artist, r.ForeignArtistId!, r.ArtistName!, null, GetImages(r), null);
        }).ToArray();

        return new(items, items.Length);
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
}
