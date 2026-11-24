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
            Logger.LogDebug("Fetching {What} starting at {Cursor}", what, cursor);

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
            yield return ParseAlbum(item);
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
            yield return ParseSong(item);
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
            yield return ParsePlaylist(item);
        }
    }

    public async IAsyncEnumerable<Artist> GetAllArtists([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in GetPagedAsync("all artists", c =>
        {
            c.IncludeItemTypes = [BaseItemKind.MusicArtist];
            c.Fields = [ItemFields.ProviderIds];
        }, cancellationToken))
        {
            yield return ParseArtist(item);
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
            yield return ParseSong(item);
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
            yield return new(
                Song: ParseSong(item),
                ItemID: item.PlaylistItemId!
            );
        }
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
        Logger.LogInformation("Requesting audio stream with container {Container}, codec {Codec}, sample rate {SampleRate}", format.Container, format.Codec, format.MaxSampleRate);

        var request = Client.Audio[Guid.Parse(songID)].Universal.ToGetRequestInformation(r =>
        {
            r.QueryParameters.Container = [format.Container.ToString()];
            r.QueryParameters.AudioCodec = format.Codec.ToString();
            r.QueryParameters.MaxAudioSampleRate = format.MaxSampleRate;
        });
        return RequestAdapter.SendPrimitiveAsync<Stream>(request, cancellationToken: cancellationToken)!;
    }

    private const string SectionContinueListening = "continue-listening";
    private const string SectionMostPlayed = "most-played";
    private const string SectionRecentlyAdded = "recently-added";

    public async Task<IReadOnlyCollection<ILibraryProvider.HomeScreenSection>> GetHomeScreenSections()
    {
        return
        [
            new(SectionMostPlayed, "Most played"),
            new(SectionRecentlyAdded, "Recently added"),
            new(SectionContinueListening, "Continue listening"),
        ];
    }

    public async Task<IReadOnlyCollection<LibraryItem>> GetHomeScreenSectionItems(string sectionId, int limit)
    {
        return sectionId switch
        {
            SectionContinueListening =>
                [..
                    (await client.Items.GetAsync(c =>
                    {
                        c.QueryParameters.Limit = limit;
                        c.QueryParameters.IncludeItemTypes = [BaseItemKind.Audio];
                        c.QueryParameters.SortBy = [ItemSortBy.DatePlayed];
                        c.QueryParameters.SortOrder = [SortOrder.Descending];
                        c.QueryParameters.Filters = [ItemFilter.IsPlayed];
                    }))!.Items!.Select(ParseLibraryItem)
                ],
            SectionMostPlayed =>
                [..
                    (await client.Items.GetAsync(c =>
                    {
                        c.QueryParameters.Limit = limit;
                        c.QueryParameters.IncludeItemTypes = [BaseItemKind.Playlist, BaseItemKind.MusicAlbum];
                        c.QueryParameters.SortBy = [ItemSortBy.PlayCount];
                        c.QueryParameters.SortOrder = [SortOrder.Descending];
                        c.QueryParameters.Filters = [ItemFilter.IsPlayed];
                    }))!.Items!.Select(ParseLibraryItem)
                ],
            SectionRecentlyAdded =>
                [..
                    (await client.Items.Latest.GetAsync(c =>
                    {
                        c.QueryParameters.Limit = limit;
                        c.QueryParameters.IncludeItemTypes = [BaseItemKind.MusicAlbum];
                    }))!.Select(ParseLibraryItem)
                ],
            _ => throw new ArgumentException($"Unknown home screen section ID: {sectionId}", nameof(sectionId)),
        };
    }

    private Album ParseAlbum(BaseItemDto item)
    {
        var id = item.Id!.Value.ToString();

        Guid mbID = Guid.Empty;
        if (item.ProviderIds?.AdditionalData.TryGetValue("MusicBrainzReleaseGroup", out var v) == true)
            mbID = (Guid)v;

        return new(
            Id: id,
            MBReleaseGroupID: mbID,
            Title: item.Name!,
            Artists: ParseShortArtists(item.ArtistItems),
            Year: item.ProductionYear ?? 0,
            TotalSeconds: ((float)item.RunTimeTicks!) / 10_000_000,
            SongCount: item.ChildCount ?? 0,
            PrimaryImage: GetImageSet(item)
        );
    }

    private Song ParseSong(BaseItemDto item)
    {
        Guid mbID = Guid.Empty;
        if (item.ProviderIds?.AdditionalData.TryGetValue("MusicBrainzTrack", out var v) == true)
            mbID = (Guid)v;

        return new(
            Id: item.Id!.Value.ToString(),
            MBTrackID: mbID,
            Title: item.Name!,
            Artists: ParseShortArtists(item.ArtistItems),
            AlbumID: item.AlbumId.ToString()!,
            Duration: ((float)item.RunTimeTicks!) / 10_000_000,
            PrimaryImage: GetImageSet(item)
        );
    }

    private Playlist ParsePlaylist(BaseItemDto item)
    {
        return new(
            Id: item.Id!.Value.ToString(),
            Title: item.Name!,
            TotalSeconds: ((float)item.RunTimeTicks!) / 10_000_000,
            SongCount: item.ChildCount!.Value,
            Overview: item.Overview,
            PrimaryImage: GetImageSet(item)
        );
    }

    private Artist ParseArtist(BaseItemDto item)
    {
        Guid mbID = Guid.Empty;
        if (item.ProviderIds?.AdditionalData.TryGetValue("MusicBrainzArtist", out var v) == true)
            mbID = (Guid)v;

        return new(
            Id: item.Id!.Value.ToString(),
            MBArtistID: mbID,
            Name: item.Name!,
            PrimaryImage: GetImageSet(item)
        );
    }

    private static ShortArtist[] ParseShortArtists(IEnumerable<NameGuidPair>? pairs)
    {
        if (pairs == null)
            return [];

        return [.. pairs.Select(p => new ShortArtist(p.Id!.Value.ToString(), p.Name!))];
    }

    private LibraryItem ParseLibraryItem(BaseItemDto item)
    {
        return item.Type!.Value switch
        {
            BaseItemDto_Type.MusicAlbum => ParseAlbum(item),
            BaseItemDto_Type.Audio => ParseSong(item),
            BaseItemDto_Type.Playlist => ParsePlaylist(item),
            _ => throw new ArgumentException($"Unknown library item type: {item.Type}", nameof(item))
        };
    }
}
