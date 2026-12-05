using Dollop.API;
using Dollop.API.Finder;

namespace Dollop.Plugins.Finder.Lidarr;

record LidarrSettings(string PublicApiEndpoint) : ISettingsObject
{
    public static string SectionName => "Settings";

    public LidarrSettings() : this("https://api.lidarr.audio/api/v0.4") { }
}

class LidarrFinder : IFinder
{
    private readonly ISettingsSection<LidarrSettings> Settings;
    private LidarrMetadataClient PublicClient;

    public LidarrFinder(ISettingsSection<LidarrSettings> settings)
    {
        Settings = settings;

        PublicClient = GetPublicClient();
        settings.Updated += () => PublicClient = GetPublicClient();
    }

    private LidarrMetadataClient GetPublicClient() => new(new(), Settings.Current.PublicApiEndpoint);

    public async Task<IReadOnlyList<FoundItem>> Search(string query, FoundItemKind? kind = null, CancellationToken cancellationToken = default)
    {
        var results = await PublicClient.Search(query, kind switch
        {
            null => LidarrSearchType.All,
            FoundItemKind.Album => LidarrSearchType.Album,
            FoundItemKind.Artist => LidarrSearchType.Artist,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        }, cancellationToken);

        return [.. results.Select(r =>
        {
            return r switch
            {
                { Album: { } album } => new FoundItem(
                    FoundItemKind.Album,
                    album.Id,
                    album.Title,
                    new(
                        $"https://coverartarchive.org/release-group/{album.Id}/front",
                        $"https://coverartarchive.org/release-group/{album.Id}/front-250"
                    )
                ),
                { Artist: { } artist } => new FoundItem(
                    FoundItemKind.Artist,
                    artist.Id,
                    artist.ArtistName,
                    GetArtistImageSet(artist)
                ),
                _ => throw new InvalidOperationException($"Unexpected Lidarr search result: {r}"),
            };
        })];
    }

    private static ImageSet GetArtistImageSet(LidarrArtist artist)
    {
        var cover = FindSuitableCover(artist.Images);
        if (cover == null) return new(null, null);

        var thumb = cover.Url.Replace("https://assets.fanart.tv/fanart/", "https://assets.fanart.tv/preview/");

        return new(cover.Url, thumb);
    }

    private static readonly string[] ImageTypePriority = ["cover", "poster", "fanart", "banner"];
    private static LidarrImage? FindSuitableCover(IReadOnlyList<LidarrImage>? images)
    {
        if (images == null || images.Count == 0)
            return null;

        foreach (var type in ImageTypePriority)
        {
            var image = images.FirstOrDefault(i => i.CoverType?.Equals(type, StringComparison.OrdinalIgnoreCase) ?? false);
            if (image != null)
                return image;
        }

        return images[0];
    }
}
