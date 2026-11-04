using Dollop.Library;
using Jellyfin.Sdk;
using Jellyfin.Sdk.Generated.Models;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Jellyfin;

internal class JellyfinLibraryProvider(JellyfinApiClient JellyfinClient, ILogger Logger) : ILibraryProvider
{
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
                    continue;

                yield return new(
                    LibraryID: item.Id!.Value.ToString(),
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
        int cursor = 0;
        while (true)
        {
            Logger.LogDebug("Fetching songs starting at {}", cursor);

            var results = await JellyfinClient.Items.GetAsync(r =>
            {
                r.QueryParameters.IncludeItemTypes = [BaseItemKind.Audio];
                r.QueryParameters.Fields = [ItemFields.ProviderIds];
                r.QueryParameters.StartIndex = cursor;
            });

            if (results?.Items == null || results.Items.Count == 0)
                break;
            cursor += results.Items.Count;

            foreach (var item in results.Items)
            {
                if (!item.ProviderIds!.AdditionalData.TryGetValue("MusicBrainzTrack", out var mbID))
                    continue;

                yield return new(
                    LibraryID: item.Id!.Value.ToString(),
                    MBTrackID: (Guid)mbID,
                    Title: item.Name!,
                    Artists: [.. item.Artists!],
                    AlbumID: item.AlbumId.ToString()!,
                    Duration: ((float)item.RunTimeTicks!) / 10_000_000,
                    PlaylistItemID: null
                );
            }
        }
    }

    public async IAsyncEnumerable<Playlist> GetAllPlaylists()
    {
        int cursor = 0;
        while (true)
        {
            Logger.LogDebug("Fetching playlists starting at {}", cursor);

            var results = await JellyfinClient.Items.GetAsync(r =>
            {
                r.QueryParameters.IncludeItemTypes = [BaseItemKind.Audio];
                r.QueryParameters.Fields = [ItemFields.ProviderIds];
                r.QueryParameters.StartIndex = cursor;
            });

            if (results?.Items == null || results.Items.Count == 0)
                break;
            cursor += results.Items.Count;

            foreach (var item in results.Items)
            {
                yield return new(
                    LibraryID: item.Id!.Value.ToString(),
                    Title: item.Name!,
                    TotalSeconds: ((float)item.RunTimeTicks!) / 10_000_000,
                    SongCount: item.ChildCount!.Value,
                    Overview: item.Overview
                );
            }
        }
    }
}
