using System.Runtime.CompilerServices;
using System.Web;
using Dollop.API;
using Jellyfin.Sdk;
using Jellyfin.Sdk.Generated.Items;
using Jellyfin.Sdk.Generated.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Kiota.Abstractions;

namespace Dollop.Plugins.Library.Jellyfin;

internal class JellyfinLibraryProvider(JellyfinApiClient client, string BaseURL, IRequestAdapter RequestAdapter, ILogger Logger) : ILibraryProvider
{
    public JellyfinApiClient Client => client;

    private async IAsyncEnumerable<BaseItemDto> GetPagedAsync(string what, Action<ItemsRequestBuilder.ItemsRequestBuilderGetQueryParameters> cfg, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        int cursor = 0;
        while (true)
        {
            Logger.LogDebug("Fetching {} starting at {}", what, cursor);

            var results = await Client.Items.GetAsync(r =>
            {
                cfg(r.QueryParameters);
                r.QueryParameters.StartIndex = cursor;
            }, cancellationToken);

            if (results?.Items == null || results.Items.Count == 0)
                break;
            cursor += results.Items.Count;

            foreach (var item in results.Items)
            {
                yield return item;
            }

            if (cursor == results.TotalRecordCount)
                break;
        }
    }

    private string GetImageURL(string itemId, int? size, string? tag)
    {
        var url = $"{BaseURL}/Items/{itemId}/Images/Primary";
        if (size.HasValue || tag != null)
        {
            var query = HttpUtility.ParseQueryString(string.Empty);
            if (size.HasValue)
                query["maxWidth"] = size.Value.ToString();
            if (tag != null)
                query["tag"] = tag;
            url += "?" + query.ToString();
        }
        return url;
    }

    private ImageSet GetImageSet(BaseItemDto item)
    {
        var id = item.Id!.Value.ToString();

        object? tag = null;
        item.ImageTags?.AdditionalData.TryGetValue("Primary", out tag);

        return new(GetImageURL(id, null, tag?.ToString()), GetImageURL(id, 64, tag?.ToString()));
    }

    public async IAsyncEnumerable<Album> GetAllAlbums([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in GetPagedAsync("all albums", c =>
        {
            c.IncludeItemTypes = [BaseItemKind.MusicAlbum];
            c.Fields = [ItemFields.ChildCount, ItemFields.ProviderIds];
        }, cancellationToken))
        {
            if (!item.ProviderIds!.AdditionalData.TryGetValue("MusicBrainzReleaseGroup", out var mbID))
                mbID = Guid.Empty;

            var id = item.Id!.Value.ToString();

            yield return new(
                Id: id,
                MBReleaseGroupID: (Guid)mbID,
                Title: item.Name!,
                Artists: [.. item.Artists!],
                Year: item.ProductionYear ?? 0,
                TotalSeconds: ((float)item.RunTimeTicks!) / 10_000_000,
                SongCount: item.ChildCount!.Value,
                PrimaryImage: GetImageSet(item)
            );
        }
    }

    public async IAsyncEnumerable<Song> GetAllSongs([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in GetPagedAsync("all songs", c =>
        {
            c.IncludeItemTypes = [BaseItemKind.Audio];
            c.Fields = [ItemFields.ChildCount, ItemFields.ProviderIds];
        }, cancellationToken))
        {
            if (!item.ProviderIds!.AdditionalData.TryGetValue("MusicBrainzTrack", out var mbID))
                mbID = Guid.Empty;

            yield return ToSong(item, (Guid)mbID);
        }
    }

    public async IAsyncEnumerable<Playlist> GetAllPlaylists([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in GetPagedAsync("all playlists", c =>
        {
            c.IncludeItemTypes = [BaseItemKind.Playlist];
            c.Fields = [ItemFields.ChildCount];
        }, cancellationToken))
        {
            yield return new(
                Id: item.Id!.Value.ToString(),
                Title: item.Name!,
                TotalSeconds: ((float)item.RunTimeTicks!) / 10_000_000,
                SongCount: item.ChildCount!.Value,
                Overview: item.Overview,
                PrimaryImage: GetImageSet(item)
            );
        }
    }

    public async IAsyncEnumerable<Song> GetContainerSongs(string containerID, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in GetPagedAsync($"container {containerID} songs", c =>
        {
            c.IncludeItemTypes = [BaseItemKind.Audio];
            c.Fields = [ItemFields.ChildCount, ItemFields.ProviderIds];
            c.ParentId = Guid.Parse(containerID);
        }, cancellationToken))
        {
            if (!item.ProviderIds!.AdditionalData.TryGetValue("MusicBrainzTrack", out var mbID))
                mbID = Guid.Empty;

            yield return ToSong(item, (Guid)mbID);
        }
    }

    public async IAsyncEnumerable<PlaylistItem> GetPlaylistItems(string playlistID, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in GetPagedAsync($"playlist {playlistID} items", c =>
        {
            c.IncludeItemTypes = [BaseItemKind.Audio];
            c.Fields = [ItemFields.ChildCount, ItemFields.ProviderIds];
            c.ParentId = Guid.Parse(playlistID);
        }, cancellationToken))
        {
            if (!item.ProviderIds!.AdditionalData.TryGetValue("MusicBrainzTrack", out var mbID))
                mbID = Guid.Empty;

            yield return new(
                Song: ToSong(item, (Guid)mbID),
                ItemID: item.PlaylistItemId!
            );
        }
    }

    private Song ToSong(BaseItemDto item, Guid mbID)
    {
        return new(
                Id: item.Id!.Value.ToString(),
                MBTrackID: mbID,
                Title: item.Name!,
                Artists: [.. item.Artists!],
                AlbumID: item.AlbumId.ToString()!,
                Duration: ((float)item.RunTimeTicks!) / 10_000_000,
                PrimaryImage: GetImageSet(item)
            );
    }

    private Task DeleteItems(IEnumerable<string> ids, CancellationToken cancellationToken = default)
    {
        return Client.Items.DeleteAsync(r => r.QueryParameters.Ids = [.. ids.Select(i => new Guid?(Guid.Parse(i)))], cancellationToken);
    }

    public Task DeletePlaylists(IEnumerable<string> ids, CancellationToken cancellationToken = default) => DeleteItems(ids, cancellationToken);

    public Task<Stream> GetAudioStream(string songID, AudioFormat[]? supportedFormats, CancellationToken cancellationToken = default)
    {
        if (supportedFormats == null)
        {
            Logger.LogInformation("Requesting audio stream with no format preference");

            return Client.Audio[Guid.Parse(songID)].Stream.GetAsync(cancellationToken: cancellationToken)!;
        }

        var format = supportedFormats[0];
        Logger.LogInformation("Requesting audio stream with container {}, codec {}, sample rate {}", format.Container, format.Codec, format.MaxSampleRate);

        var request = Client.Audio[Guid.Parse(songID)].Universal.ToGetRequestInformation(r =>
        {
            r.QueryParameters.Container = [format.Container.ToString()];
            r.QueryParameters.AudioCodec = format.Codec.ToString();
            r.QueryParameters.MaxAudioSampleRate = format.MaxSampleRate;
        });
        return RequestAdapter.SendPrimitiveAsync<Stream>(request, cancellationToken: cancellationToken)!;
    }
}
