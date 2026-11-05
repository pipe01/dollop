using Dollop.Library;
using Jellyfin.Sdk;
using Jellyfin.Sdk.Generated.Items;
using Jellyfin.Sdk.Generated.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Kiota.Abstractions;

namespace Dollop.Plugins.Jellyfin;

internal class JellyfinLibraryProvider(JellyfinApiClient JellyfinClient, ILogger Logger) : ILibraryProvider
{
    private async IAsyncEnumerable<BaseItemDto> GetPagedAsync(Action<ItemsRequestBuilder.ItemsRequestBuilderGetQueryParameters> cfg)
    {
        int cursor = 0;
        while (true)
        {
            Logger.LogDebug("Fetching albums starting at {}", cursor);

            var results = await JellyfinClient.Items.GetAsync(r =>
            {
                cfg(r.QueryParameters);
                r.QueryParameters.StartIndex = cursor;
            });

            if (results?.Items == null || results.Items.Count == 0)
                break;
            cursor += results.Items.Count;

            foreach (var item in results.Items)
            {
                yield return item;
            }
        }
    }

    public async IAsyncEnumerable<Album> GetAllAlbums()
    {
        await foreach (var item in GetPagedAsync(c =>
        {
            c.IncludeItemTypes = [BaseItemKind.MusicAlbum];
            c.Fields = [ItemFields.ChildCount, ItemFields.ProviderIds];
        }))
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

    public async IAsyncEnumerable<Song> GetAllSongs()
    {
        await foreach (var item in GetPagedAsync(c =>
        {
            c.IncludeItemTypes = [BaseItemKind.Audio];
            c.Fields = [ItemFields.ChildCount, ItemFields.ProviderIds];
        }))
        {
            if (!item.ProviderIds!.AdditionalData.TryGetValue("MusicBrainzTrack", out var mbID))
                continue;

            yield return ToSong(item, (Guid)mbID);
        }
    }

    public async IAsyncEnumerable<Playlist> GetAllPlaylists()
    {
        await foreach (var item in GetPagedAsync(c =>
        {
            c.IncludeItemTypes = [BaseItemKind.Playlist];
            c.Fields = [ItemFields.ChildCount];
        }))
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

    public async IAsyncEnumerable<Song> GetContainerSongs(string containerID)
    {
        await foreach (var item in GetPagedAsync(c =>
        {
            c.IncludeItemTypes = [BaseItemKind.Audio];
            c.Fields = [ItemFields.ChildCount, ItemFields.ProviderIds];
            c.ParentId = Guid.Parse(containerID);
        }))
        {
            if (!item.ProviderIds!.AdditionalData.TryGetValue("MusicBrainzTrack", out var mbID))
                continue;

            yield return ToSong(item, (Guid)mbID);
        }
    }

    public async IAsyncEnumerable<PlaylistItem> GetPlaylistItems(string playlistID)
    {
        await foreach (var item in GetPagedAsync(c =>
        {
            c.IncludeItemTypes = [BaseItemKind.Audio];
            c.Fields = [ItemFields.ChildCount, ItemFields.ProviderIds];
            c.ParentId = Guid.Parse(playlistID);
        }))
        {
            if (!item.ProviderIds!.AdditionalData.TryGetValue("MusicBrainzTrack", out var mbID))
                continue;

            yield return new(
                Song: ToSong(item, (Guid)mbID),
                ItemID: item.PlaylistItemId!
            );
        }
    }

    private static Song ToSong(BaseItemDto item, Guid mbID)
    {
        return new(
                LibraryID: item.Id!.Value.ToString(),
                MBTrackID: mbID,
                Title: item.Name!,
                Artists: [.. item.Artists!],
                AlbumID: item.AlbumId.ToString()!,
                Duration: ((float)item.RunTimeTicks!) / 10_000_000
            );
    }

    private Task DeleteItems(IEnumerable<string> ids)
    {
        return JellyfinClient.Items.DeleteAsync(r => r.QueryParameters.Ids = [.. ids.Select(i => new Guid?(Guid.Parse(i)))]);
    }

    public Task DeletePlaylists(IEnumerable<string> ids) => DeleteItems(ids);

    public Task<Stream> GetAudioStream(string songID)
    {
        return JellyfinClient.Audio[Guid.Parse(songID)].Stream.GetAsync()!;
    }
}
