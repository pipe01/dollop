using Dollop.Core.Library;
using Jellyfin.Sdk;
using Jellyfin.Sdk.Generated.Models;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Jellyfin;

internal class JellyfinLibraryProvider(JellyfinApiClient JellyfinClient, ILogger Logger) : ILibraryProvider
{
    public string ID => "jellyfin";
    public string Name => "Jellyfin";

    public async IAsyncEnumerable<Album> GetAllAlbums()
    {
        int cursor = 0;
        while (true)
        {
            Logger.LogDebug("Fetching albums starting at {}", cursor);

            var results = await JellyfinClient.Items.GetAsync(r =>
            {
                r.QueryParameters.IncludeItemTypes = [BaseItemKind.MusicAlbum];
                r.QueryParameters.Fields = [ItemFields.ChildCount, ItemFields.ProviderIds];
                r.QueryParameters.StartIndex = cursor;
            });

            if (results?.Items == null || results.Items.Count == 0)
                break;
            cursor += results.Items.Count;

            foreach (var item in results.Items)
            {
                if (!item.ProviderIds!.AdditionalData.TryGetValue("MusicBrainzReleaseGroup", out var mbID))
                {
                    continue;
                }

                yield return new(
                    LibraryID: item.Id!.Value,
                    MBReleaseGroupID: (Guid)mbID,
                    Title: item.Name!,
                    Artists: [.. item.Artists!],
                    Year: item.ProductionYear ?? 0,
                    TotalSeconds: ((float)item.RunTimeTicks!) / 10_000_000,
                    SongCount: item.ChildCount!.Value
                );
            }
        }
    }

    public async IAsyncEnumerable<Song> GetAllSongs()
    {
        yield break;
    }
}
