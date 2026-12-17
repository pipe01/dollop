using System.Collections.Concurrent;
using System.Web;
using Dollop.API;
using Jellyfin.Sdk;
using Jellyfin.Sdk.Generated.Items;
using Jellyfin.Sdk.Generated.Models;
using Jellyfin.Sdk.WebSockets;
using Microsoft.Extensions.Logging;
using Microsoft.Kiota.Abstractions;

namespace Dollop.Plugins.Library.Jellyfin;

internal class JellyfinLibraryProvider : ILibraryProvider, IDisposable
{
    public JellyfinApiClient Client { get; private set; }

    public event Action? Updated;

    private static readonly ItemFields[] AlbumFields = [ItemFields.ChildCount, ItemFields.ProviderIds];
    private static readonly ItemFields[] SongFields = [ItemFields.ProviderIds];
    private static readonly ItemFields[] PlaylistFields = [ItemFields.ChildCount];
    private static readonly ItemFields[] ArtistFields = [ItemFields.ProviderIds];
    private static readonly ItemFields[] LibraryItemFields = [.. AlbumFields.Union(SongFields).Union(PlaylistFields).Union(ArtistFields)];

    private readonly ConcurrentDictionary<Guid, Guid?> ItemByMB = [];
    private readonly SemaphoreSlim MbidFetchLock = new(1, 1);
    private bool HasPopulatedItemByMB;

    private readonly JellyfinWebSocketClient Websocket;
    private readonly string BaseURL;
    private readonly IRequestAdapter RequestAdapter;
    private readonly ILogger Logger;

    private const string SectionContinueListening = "continue-listening";
    private const string SectionMostPlayed = "most-played";
    private const string SectionRecentlyAdded = "recently-added";

    public JellyfinLibraryProvider(
        JellyfinApiClient client,
        JellyfinSdkSettings sdkSettings,
        string baseURL,
        IRequestAdapter requestAdapter,
        ILogger logger
    )
    {
        Client = client;
        BaseURL = baseURL;
        RequestAdapter = requestAdapter;
        Logger = logger;

        Websocket = new(sdkSettings);
        Websocket.Subscribe<LibraryChangedMessage>(msg => Task.Run(() => Updated?.Invoke()));
    }

    private async Task<PageWithTotal<T>> GetPageAsync<T>(string what, int offset, int limit, Action<ItemsRequestBuilder.ItemsRequestBuilderGetQueryParameters> cfg, Func<BaseItemDto, T> parse, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Fetching {What} starting at {Offset} with limit {Limit}", what, offset, limit);

        var results = await Client.Items.GetAsync(r =>
        {
            cfg(r.QueryParameters);
            r.QueryParameters.StartIndex = offset;
            r.QueryParameters.Limit = limit;
        }, cancellationToken);

        var items = results?.Items?.Select(parse).ToArray() ?? [];
        return new(items, results?.TotalRecordCount ?? items.Length);
    }

    private string GetImageURL(string itemId, int? size, string? tag)
    {
        var url = $"{BaseURL}/Items/{itemId}/Images/Primary";
        var query = HttpUtility.ParseQueryString("cors=1");

        if (size.HasValue)
            query["maxWidth"] = size.Value.ToString();
        if (tag != null)
            query["tag"] = tag;

        return $"{url}?{query}";
    }

    private ImageSet GetImageSet(BaseItemDto item)
    {
        var id = item.Id!.Value.ToString();

        object? tag = null;
        item.ImageTags?.AdditionalData.TryGetValue("Primary", out tag);

        return new(GetImageURL(id, null, tag?.ToString()), GetImageURL(id, 64, tag?.ToString()));
    }

    public Task<PageWithTotal<Album>> GetAllAlbums(int offset, int limit, CancellationToken cancellationToken = default)
    {
        return GetPageAsync("all albums", offset, limit, c =>
        {
            c.IncludeItemTypes = [BaseItemKind.MusicAlbum];
            c.Fields = AlbumFields;
        }, ParseAlbum, cancellationToken);
    }

    public Task<PageWithTotal<Song>> GetAllSongs(int offset, int limit, CancellationToken cancellationToken = default)
    {
        return GetPageAsync("all songs", offset, limit, c =>
        {
            c.IncludeItemTypes = [BaseItemKind.Audio];
            c.Fields = SongFields;
        }, ParseSong, cancellationToken);
    }

    public Task<PageWithTotal<Playlist>> GetAllPlaylists(int offset, int limit, CancellationToken cancellationToken = default)
    {
        return GetPageAsync("all playlists", offset, limit, c =>
        {
            c.IncludeItemTypes = [BaseItemKind.Playlist];
            c.Fields = PlaylistFields;
        }, ParsePlaylist, cancellationToken);
    }

    public Task<PageWithTotal<Artist>> GetAllArtists(int offset, int limit, CancellationToken cancellationToken = default)
    {
        return GetPageAsync("all artists", offset, limit, c =>
        {
            c.IncludeItemTypes = [BaseItemKind.MusicArtist];
            c.Fields = ArtistFields;
        }, ParseArtist, cancellationToken);
    }

    private async Task<T?> GetSingleAsync<T>(string what, string id, BaseItemKind kind, ItemFields[] fields, Func<BaseItemDto, T> parse, CancellationToken cancellationToken) where T : class
    {
        if (!Guid.TryParse(id, out var guid))
            return null;

        Logger.LogDebug("Fetching {What} {Id}", what, id);

        var results = await Client.Items.GetAsync(r =>
        {
            r.QueryParameters.Ids = [guid];
            r.QueryParameters.IncludeItemTypes = [kind];
            r.QueryParameters.Fields = fields;
            r.QueryParameters.Recursive = true;
        }, cancellationToken);

        var item = results?.Items?.FirstOrDefault();
        return item == null ? null : parse(item);
    }

    public Task<Album?> GetAlbum(string id, CancellationToken cancellationToken = default)
        => GetSingleAsync("album", id, BaseItemKind.MusicAlbum, AlbumFields, ParseAlbum, cancellationToken);

    public Task<Song?> GetSong(string id, CancellationToken cancellationToken = default)
        => GetSingleAsync("song", id, BaseItemKind.Audio, SongFields, ParseSong, cancellationToken);

    public Task<Playlist?> GetPlaylist(string id, CancellationToken cancellationToken = default)
        => GetSingleAsync("playlist", id, BaseItemKind.Playlist, PlaylistFields, ParsePlaylist, cancellationToken);

    public Task<Artist?> GetArtist(string id, CancellationToken cancellationToken = default)
        => GetSingleAsync("artist", id, BaseItemKind.MusicArtist, ArtistFields, ParseArtist, cancellationToken);

    public Task<PageWithTotal<Album>> GetArtistAlbums(string artistID, int offset, int limit, CancellationToken cancellationToken = default)
    {
        return GetPageAsync("artist albums", offset, limit, c =>
        {
            c.IncludeItemTypes = [BaseItemKind.MusicAlbum];
            c.Fields = AlbumFields;
            c.AlbumArtistIds = [Guid.Parse(artistID)];
            c.SortBy = [ItemSortBy.PremiereDate, ItemSortBy.ProductionYear, ItemSortBy.SortName];
            c.SortOrder = [SortOrder.Descending, SortOrder.Descending, SortOrder.Ascending];
        }, ParseAlbum, cancellationToken);
    }

    public Task<PageWithTotal<Song>> GetContainerSongs(string containerID, int offset, int limit, CancellationToken cancellationToken = default)
    {
        return GetPageAsync($"container {containerID} songs", offset, limit, c =>
        {
            c.IncludeItemTypes = [BaseItemKind.Audio];
            c.Fields = SongFields;
            c.ParentId = Guid.Parse(containerID);
        }, ParseSong, cancellationToken);
    }

    public async Task<PageWithTotal<PlaylistItem>> GetPlaylistItems(string playlistID, int offset, int limit, CancellationToken cancellationToken = default)
    {
        var results = await Client.Playlists[Guid.Parse(playlistID)].Items.GetAsync(r =>
        {
            r.QueryParameters.Fields = SongFields;
            r.QueryParameters.StartIndex = offset;
            r.QueryParameters.Limit = limit;
        }, cancellationToken);

        var items = results?.Items?.Select(item => new PlaylistItem(
            Song: ParseSong(item),
            ItemID: item.PlaylistItemId!
        )).ToArray() ?? [];

        return new(items, results?.TotalRecordCount ?? items.Length);
    }

    private Task DeleteItems(IEnumerable<string> ids, CancellationToken cancellationToken = default)
    {
        return Client.Items.DeleteAsync(r => r.QueryParameters.Ids = [.. ids.Select(i => new Guid?(Guid.Parse(i)))], cancellationToken);
    }

    public Task DeletePlaylists(IEnumerable<string> ids, CancellationToken cancellationToken = default) => DeleteItems(ids, cancellationToken);

    public async Task<string> CreatePlaylist(string name, IEnumerable<string> initialSongs, CancellationToken cancellationToken = default)
    {
        var result = await Client.Playlists.PostAsync(new()
        {
            Ids = [.. initialSongs.Select(id => Guid.Parse(id) as Guid?)],
            MediaType = CreatePlaylistDto_MediaType.Audio,
            Name = name,
        }, cancellationToken: cancellationToken) ?? throw new InvalidOperationException("Failed to create playlist");
        return result.Id!;
    }

    public async Task MovePlaylistItem(string playlistId, string itemId, int toIndex, CancellationToken cancellationToken = default)
    {
        // Note: as of writing this (2026-12-03), Jellyfin properly cannot handle uniquely referring to playlist items
        // that point to a song that appears multiple times in the playlist.

        await Client.Playlists[Guid.Parse(playlistId)].Items[itemId].Move[toIndex].PostAsync(cancellationToken: cancellationToken);
    }

    public async Task RemovePlaylistItems(string playlistId, IEnumerable<string> itemIds, CancellationToken cancellationToken = default)
    {
        await Client.Playlists[Guid.Parse(playlistId)].Items.DeleteAsync(c =>
        {
            c.QueryParameters.EntryIds = [.. itemIds];
        }, cancellationToken);
    }

    public async Task AddPlaylistItems(string playlistId, IEnumerable<string> itemIds, CancellationToken cancellationToken = default)
    {
        // TODO: Somehow prevent users from adding duplicate items, but there isn't a clean way to detect that with Jellyfin's API AFAICT

        await Client.Playlists[Guid.Parse(playlistId)].Items.PostAsync(c =>
        {
            c.QueryParameters.Ids = [.. itemIds.Select(Guid.Parse)];
        }, cancellationToken);
    }

    public async Task<AudioStream> GetAudioStream(string songID, AudioFormat[]? supportedFormats, CancellationToken cancellationToken = default)
    {
        var format = supportedFormats?[0] ?? new(AudioContainer.OGG, AudioCodec.Vorbis, 48000);
        Logger.LogInformation("Requesting audio stream with container {Container}, codec {Codec}, sample rate {SampleRate}", format.Container, format.Codec, format.MaxSampleRate);

        var request = Client.Audio[Guid.Parse(songID)].Universal.ToGetRequestInformation(r =>
        {
            r.QueryParameters.Container = [format.Container.ToString()];
            r.QueryParameters.AudioCodec = format.Codec.ToString();
            r.QueryParameters.MaxAudioSampleRate = format.MaxSampleRate;
        });
        var data = await RequestAdapter.SendPrimitiveAsync<Stream>(request, cancellationToken: cancellationToken);
        return new(data!, format);
    }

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
                    (await Client.Items.GetAsync(c =>
                    {
                        c.QueryParameters.Limit = limit;
                        c.QueryParameters.IncludeItemTypes = [BaseItemKind.Audio];
                        c.QueryParameters.SortBy = [ItemSortBy.DatePlayed];
                        c.QueryParameters.SortOrder = [SortOrder.Descending];
                        c.QueryParameters.Filters = [ItemFilter.IsPlayed];
                        c.QueryParameters.Fields = LibraryItemFields;
                    }))!.Items!.Select(ParseLibraryItem)
                ],
            SectionMostPlayed =>
                [..
                    (await Client.Items.GetAsync(c =>
                    {
                        c.QueryParameters.Limit = limit;
                        c.QueryParameters.IncludeItemTypes = [BaseItemKind.Playlist, BaseItemKind.MusicAlbum];
                        c.QueryParameters.SortBy = [ItemSortBy.PlayCount];
                        c.QueryParameters.SortOrder = [SortOrder.Descending];
                        c.QueryParameters.Filters = [ItemFilter.IsPlayed];
                        c.QueryParameters.Fields = LibraryItemFields;
                    }))!.Items!.Select(ParseLibraryItem)
                ],
            SectionRecentlyAdded =>
                [..
                    (await Client.Items.Latest.GetAsync(c =>
                    {
                        c.QueryParameters.Limit = limit;
                        c.QueryParameters.IncludeItemTypes = [BaseItemKind.MusicAlbum];
                        c.QueryParameters.Fields = LibraryItemFields;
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
        {
            mbID = (Guid)v;
            ItemByMB[mbID] = item.Id!.Value;
        }

        return new(
            Id: id,
            MBReleaseGroupID: mbID,
            Title: item.Name!,
            Artists: ParseShortArtists(item.AlbumArtists),
            Year: item.ProductionYear ?? 0,
            TotalSeconds: ((float)(item.RunTimeTicks ?? 0)) / 10_000_000,
            SongCount: item.ChildCount ?? 0,
            PrimaryImage: GetImageSet(item),
            ShareUrl: GetWebDetailUrl(id)
        );
    }

    private Song ParseSong(BaseItemDto item)
    {
        var id = item.Id!.Value.ToString();

        Guid mbID = Guid.Empty;
        if (item.ProviderIds?.AdditionalData.TryGetValue("MusicBrainzTrack", out var v) == true)
            mbID = (Guid)v;

        return new(
            Id: id,
            MBTrackID: mbID,
            Title: item.Name!,
            Artists: ParseShortArtists(item.ArtistItems),
            AlbumID: item.AlbumId.ToString()!,
            Duration: ((float)item.RunTimeTicks!) / 10_000_000,
            PrimaryImage: GetImageSet(item),
            IndexInAlbum: (item.IndexNumber ?? 1) - 1,
            ShareUrl: GetWebDetailUrl(id)
        );
    }

    private Playlist ParsePlaylist(BaseItemDto item)
    {
        var id = item.Id!.Value.ToString();

        return new(
            Id: id,
            Title: item.Name!,
            TotalSeconds: ((float)item.RunTimeTicks!) / 10_000_000,
            SongCount: item.ChildCount!.Value,
            Overview: item.Overview,
            PrimaryImage: GetImageSet(item),
            ShareUrl: GetWebDetailUrl(id)
        );
    }

    private Artist ParseArtist(BaseItemDto item)
    {
        var id = item.Id!.Value.ToString();

        Guid mbID = Guid.Empty;
        if (item.ProviderIds?.AdditionalData.TryGetValue("MusicBrainzArtist", out var v) == true)
        {
            mbID = (Guid)v;
            ItemByMB[mbID] = item.Id!.Value;
        }

        return new(
            Id: id,
            MBArtistID: mbID,
            Name: item.Name!,
            PrimaryImage: GetImageSet(item),
            ShareUrl: GetWebDetailUrl(id)
        );
    }

    private string GetWebDetailUrl(string id) => $"{BaseURL}/web/#/details?id={id}";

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
            BaseItemDto_Type.MusicArtist => ParseArtist(item),
            _ => throw new ArgumentException($"Unknown library item type: {item.Type}", nameof(item))
        };
    }

    public async Task<IReadOnlyCollection<SongWithPlayCount>> GetMostPlayedArtistSongs(string artistId, int limit, CancellationToken cancellationToken = default)
    {
        var result = await Client.Items.GetAsync(c =>
        {
            c.QueryParameters.IncludeItemTypes = [BaseItemKind.Audio];
            c.QueryParameters.Fields = SongFields;
            c.QueryParameters.ArtistIds = [Guid.Parse(artistId)];
            c.QueryParameters.Limit = limit;
            c.QueryParameters.SortBy = [ItemSortBy.PlayCount];
            c.QueryParameters.SortOrder = [SortOrder.Descending];
        }, cancellationToken);

        return result?.Items?.Select(i => new SongWithPlayCount(ParseSong(i), i.UserData?.PlayCount ?? 0)).ToArray() ?? [];
    }

    public Task<PageWithTotal<LibraryItem>> GetSidebarItems(SidebarQueryOptions options, int offset, int limit, CancellationToken cancellationToken)
    {
        return GetPageAsync("sidebar items", offset, limit, c =>
        {
            c.IncludeItemTypes = options.OnlyKind is { } kind
                ? [TranslateKind(kind)]
                : [BaseItemKind.MusicAlbum, BaseItemKind.Playlist, BaseItemKind.MusicArtist];
            c.Fields = LibraryItemFields;
            c.StartIndex = offset;
            c.Limit = limit;
            c.SearchTerm = options.Query;

            switch (options.SortOrder)
            {
                case SidebarQuerySortOrder.Recents:
                    c.SortBy = [ItemSortBy.DatePlayed, ItemSortBy.SortName];
                    c.SortOrder = [SortOrder.Descending, SortOrder.Ascending];
                    break;

                case SidebarQuerySortOrder.RecentlyAdded:
                    c.SortBy = [ItemSortBy.DateCreated, ItemSortBy.SortName];
                    c.SortOrder = [SortOrder.Descending, SortOrder.Ascending];
                    break;

                case SidebarQuerySortOrder.Alphabetical:
                    c.SortBy = [ItemSortBy.SortName];
                    c.SortOrder = [SortOrder.Ascending];
                    break;
            }
        }, ParseLibraryItem, cancellationToken);
    }

    private static BaseItemKind TranslateKind(LibraryItemKind kind)
    {
        return kind switch
        {
            LibraryItemKind.Album => BaseItemKind.MusicAlbum,
            LibraryItemKind.Song => BaseItemKind.Audio,
            LibraryItemKind.Playlist => BaseItemKind.Playlist,
            LibraryItemKind.Artist => BaseItemKind.MusicArtist,
            _ => throw new ArgumentException($"Unknown library item kind: {kind}", nameof(kind))
        };
    }

    public Task<string?> GetArtistIdFromMbid(Guid mbId, CancellationToken cancellationToken = default) => GetItemIdFromMbid(mbId, cancellationToken);
    public Task<string?> GetAlbumIdFromMbid(Guid mbId, CancellationToken cancellationToken = default) => GetItemIdFromMbid(mbId, cancellationToken);

    private async Task<string?> GetItemIdFromMbid(Guid mbId, CancellationToken cancellationToken)
    {
        if (ItemByMB.TryGetValue(mbId, out var id))
            return id.ToString();

        await PopulateCorrelationCache(cancellationToken);

        if (ItemByMB.TryGetValue(mbId, out id))
            return id.ToString();

        return null;
    }

    private async Task PopulateCorrelationCache(CancellationToken cancellationToken)
    {
        await MbidFetchLock.WaitAsync();
        try
        {
            if (HasPopulatedItemByMB)
                return;
            HasPopulatedItemByMB = true;

            int cursor = 0, total;
            do
            {
                var results = await Client.Items.GetAsync(c =>
                {
                    c.QueryParameters.IncludeItemTypes = [BaseItemKind.MusicAlbum, BaseItemKind.MusicArtist];
                    c.QueryParameters.Fields = [ItemFields.ProviderIds];
                    c.QueryParameters.StartIndex = cursor;
                    c.QueryParameters.Limit = 500;
                }, cancellationToken);
                if (results?.Items == null) break;

                total = results.TotalRecordCount!.Value;

                foreach (var item in results.Items)
                {
                    switch (item.Type!.Value)
                    {
                        case BaseItemDto_Type.MusicAlbum: ParseAlbum(item); break;
                        case BaseItemDto_Type.MusicArtist: ParseArtist(item); break;
                    }
                }

                cursor += results.Items.Count;
            } while (cursor < total);
        }
        finally
        {
            MbidFetchLock.Release();
        }
    }

    public void Reload()
    {
        ItemByMB.Clear();
        HasPopulatedItemByMB = false;
    }

    public async Task<PageWithTotal<LibraryItem>> Search(string query, IReadOnlySet<LibraryItemKind> includeKinds, int offset, int limit, CancellationToken cancellationToken = default)
    {
        if (includeKinds.Count == 0)
            return new([], 0);

        return await GetPageAsync("search results", offset, limit, c =>
        {
            c.IncludeItemTypes = [.. includeKinds.Select(TranslateKind)];
            c.Fields = LibraryItemFields;
            c.SearchTerm = query;
        }, ParseLibraryItem, cancellationToken);
    }

    public void Dispose()
    {
        Websocket.Dispose();
    }

    public async Task<Lyrics?> GetLyrics(string songId, CancellationToken cancellationToken = default)
    {
        LyricDto? resp;
        try
        {
            resp = await Client.Audio[Guid.Parse(songId)].Lyrics.GetAsync(cancellationToken: cancellationToken);
        }
        catch (ProblemDetails d) when (d.ResponseStatusCode == 404)
        {
            return null;
        }

        if (resp?.Lyrics == null || resp.Lyrics.Count == 0)
            return null;

        var lines = resp.Lyrics.Select(l => l.Text!).ToArray();
        var times = resp.Lyrics[0].Start == null ? null : resp.Lyrics.Select(l => (float)l.Start!.Value / 10_000_000).ToArray();

        return new(lines, times);
    }
}
