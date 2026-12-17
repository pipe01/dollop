using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using Dollop.API;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Library.Fake;

internal class FakeLibraryProvider : ILibraryProvider
{
    /// <summary>Length of the embedded tone.ogg; every song reports this duration so progress and the actual audio agree.</summary>
    private const float ToneSeconds = 20;

    private static readonly Lazy<byte[]> ToneBytes = new(() =>
    {
        using var res = typeof(FakeLibraryProvider).Assembly.GetManifestResourceStream("tone.ogg")
            ?? throw new InvalidOperationException("tone.ogg resource missing");
        using var ms = new MemoryStream();
        res.CopyTo(ms);
        return ms.ToArray();
    });

    private readonly FakeLibraryOptions Options;
    private readonly ILogger Logger;

    private readonly Artist[] Artists;
    private readonly Album[] Albums;
    private readonly Song[] Songs;
    private readonly int[] PlayCounts;
    private readonly Dictionary<string, List<int>> ArtistSongIndexes = [];
    private readonly Dictionary<string, Song[]> AlbumSongs = [];
    private readonly Dictionary<string, List<Album>> ArtistAlbums = [];
    private readonly Dictionary<string, Artist> ArtistsById;
    private readonly Dictionary<string, Album> AlbumsById;
    private readonly Dictionary<string, Song> SongsById;
    // Concurrent because created playlists are added while the sidebar may be reading it
    private readonly ConcurrentDictionary<string, DateTime> AddedAt = [];
    private readonly Dictionary<string, DateTime> LastPlayedAt = [];

    private readonly Lock PlaylistsLock = new();
    private readonly Dictionary<string, (Playlist Playlist, PlaylistItem[] Items)> Playlists = [];
    /// <summary>Index for the next created playlist's ID, after the generated ones. Guarded by <see cref="PlaylistsLock"/>.</summary>
    private int NextPlaylistIndex;
    /// <summary>Counter for item IDs of songs added to playlists after generation. Generated items use "playlist-position" IDs instead.</summary>
    private long NextItemId;

    // Only Dollop itself changes the fake library, so there are no outside changes to report
    public event Action? Updated { add { } remove { } }

    public FakeLibraryProvider(FakeLibraryOptions options, ILogger logger)
    {
        Options = options;
        Logger = logger;

        var sw = Stopwatch.StartNew();
        var rng = new Random(options.Seed);
        var names = new NameGenerator(rng, options.WeirdNameChance);

        Artists = new Artist[options.Artists];
        for (int i = 0; i < Artists.Length; i++)
        {
            var name = names.ArtistName();
            var artistId = Id(1, i);
            Artists[i] = new(artistId, Guid.Empty, name, Image(name, rng.Next(360), round: true), ShareUrl("artist", artistId));
        }

        // Spread songs over albums unevenly, like a real library: most albums ~10 tracks, a few huge ones, some singles
        var songsPerAlbum = new int[options.Albums];
        for (int s = 0; s < options.Songs; s++)
        {
            var a = rng.NextDouble() < 0.02 ? rng.Next(Math.Min(options.Albums, 50)) : rng.Next(options.Albums);
            songsPerAlbum[a]++;
        }

        var albums = new List<Album>(options.Albums);
        var songs = new List<Song>(options.Songs);
        for (int a = 0; a < options.Albums; a++)
            AddAlbum(rng, names, PickArtists(rng), songsPerAlbum[a], albums, songs);
        Songs = [.. songs];

        for (int p = 0; p < options.Playlists && Songs.Length > 0; p++)
            AddPlaylist(rng, names, p, rng.Next(1, options.PlaylistSize * 2 + 1), () => $"{p + 1}. {names.PlaylistTitle()}");

        // A few much bigger playlists, generated after the regular ones so they don't change those for a given seed.
        // The first is exactly bigPlaylistSize; the rest are spread between a fifth of that and the full size.
        for (int b = 0; b < options.BigPlaylists && Songs.Length > 0; b++)
        {
            var size = b == 0 ? options.BigPlaylistSize : rng.Next(Math.Max(1, options.BigPlaylistSize / 5), options.BigPlaylistSize + 1);
            AddPlaylist(rng, names, options.Playlists + b, size, () => $"Big {b + 1}. {names.PlaylistTitle()} ({size:N0} songs)");
        }

        // A few artists with hundreds of albums each. Separate generator, and added after everything else,
        // so they don't change the rest of the library for a given seed.
        // The first artist gets exactly bigArtistAlbums; the rest between a fifth of that and the full count.
        var bigRng = new Random(options.Seed ^ 0x42494741);
        var bigNames = new NameGenerator(bigRng, options.WeirdNameChance);
        for (int b = 0; b < options.BigArtists; b++)
        {
            var count = b == 0 ? options.BigArtistAlbums : bigRng.Next(Math.Max(1, options.BigArtistAlbums / 5), options.BigArtistAlbums + 1);
            for (int i = 0; i < count; i++)
                AddAlbum(bigRng, bigNames, [ToShort(Artists[b])], bigRng.Next(1, 13), albums, songs);
            Logger.LogInformation("Fake artist {Name} ({Id}) has {Count} extra albums", Artists[b].Name, Artists[b].Id, count);
        }
        Albums = [.. albums];
        Songs = [.. songs];

        // Separate generator so play counts don't change the rest of the library for a given seed.
        // Cubed so most songs have few plays and a handful have many, like a real listening history.
        var playRng = new Random(options.Seed ^ 0x504C4159);
        PlayCounts = new int[Songs.Length];
        for (int s = 0; s < Songs.Length; s++)
        {
            PlayCounts[s] = (int)(Math.Pow(playRng.NextDouble(), 3) * 500);
            foreach (var artist in Songs[s].Artists)
            {
                if (!ArtistSongIndexes.TryGetValue(artist.Id, out var list))
                    ArtistSongIndexes[artist.Id] = list = [];
                list.Add(s);
            }
        }

        ArtistsById = Artists.ToDictionary(a => a.Id);
        AlbumsById = Albums.ToDictionary(a => a.Id);
        SongsById = Songs.ToDictionary(s => s.Id);

        NextPlaylistIndex = options.Playlists + options.BigPlaylists;
        GenerateDates(options.Seed);

        Logger.LogInformation("Generated fake library with {Artists} artists, {Albums} albums, {Songs} songs and {Playlists} playlists in {Elapsed}ms",
            Artists.Length, Albums.Length, Songs.Length, Playlists.Count, sw.ElapsedMilliseconds);
    }

    /// <summary>Generates an album with <paramref name="trackCount"/> songs and appends it and its songs to the lists.</summary>
    private void AddAlbum(Random rng, NameGenerator names, ShortArtist[] albumArtists, int trackCount, List<Album> albums, List<Song> songs)
    {
        var title = $"{albums.Count + 1}. {names.AlbumTitle()}";
        var albumId = Id(2, albums.Count);
        var image = Image(title, rng.Next(360), round: false);

        var tracks = new Song[trackCount];
        for (int t = 0; t < tracks.Length; t++)
        {
            // Occasional featured artist on a track
            var trackArtists = rng.NextDouble() < 0.1 ? [.. albumArtists, ToShort(Artists[rng.Next(Artists.Length)])] : albumArtists;
            var songId = Id(3, songs.Count);
            tracks[t] = new(songId, Guid.Empty, names.SongTitle(), trackArtists, albumId, ToneSeconds, image, t, ShareUrl("song", songId));
            songs.Add(tracks[t]);
        }

        AlbumSongs[albumId] = tracks;
        var album = new Album(albumId, Guid.Empty, title, albumArtists, rng.Next(1960, 2027), tracks.Length * ToneSeconds, tracks.Length, image, ShareUrl("album", albumId));
        albums.Add(album);

        // Like Jellyfin's AlbumArtistIds: only album artists, not artists featured on a track
        foreach (var artist in albumArtists)
        {
            if (!ArtistAlbums.TryGetValue(artist.Id, out var list))
                ArtistAlbums[artist.Id] = list = [];
            list.Add(album);
        }
    }

    private void AddPlaylist(Random rng, NameGenerator names, int index, int size, Func<string> makeTitle)
    {
        var items = new PlaylistItem[size];
        for (int i = 0; i < size; i++)
            items[i] = new(Songs[rng.Next(Songs.Length)], $"{index}-{i}");

        // Title after items, to keep the same random sequence as before for a given seed
        var title = makeTitle();
        var playlistId = Id(4, index);
        Playlists[playlistId] = (
            new(playlistId, title, size * ToneSeconds, size, rng.NextDouble() < 0.5 ? names.Sentence() : null, Image(title, rng.Next(360), round: false), ShareUrl("playlist", playlistId)),
            items
        );
    }

    /// <summary>
    /// Generates fake "added" and "last played" dates for the sidebar's sort orders.
    /// Uses its own generator so it doesn't change the rest of the library for a given seed.
    /// </summary>
    private void GenerateDates(int seed)
    {
        var rng = new Random(seed ^ 0x44415445);
        var start = new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var span = TimeSpan.FromDays(5 * 365);
        var end = start + span;

        // Albums were added in the order they were generated, matching the home screen's "Recently added" section.
        // Their songs were added with them, and an artist was added along with their first album.
        for (int a = 0; a < Albums.Length; a++)
        {
            var added = start + span * ((double)a / Albums.Length);
            AddedAt[Albums[a].Id] = added;
            foreach (var song in AlbumSongs[Albums[a].Id])
                AddedAt[song.Id] = added;
            foreach (var artist in Albums[a].Artists)
                AddedAt.TryAdd(artist.Id, added);
        }

        // Artists that are only ever featured on tracks, and playlists, get a random date
        foreach (var artist in Artists)
            AddedAt.TryAdd(artist.Id, start + span * rng.NextDouble());
        foreach (var id in Playlists.Keys)
            AddedAt[id] = start + span * rng.NextDouble();

        // About a third of everything has been played at some point in the last 90 days
        IEnumerable<string> allIds = [.. Albums.Select(a => a.Id), .. Songs.Select(s => s.Id), .. Artists.Select(a => a.Id), .. Playlists.Keys];
        foreach (var id in allIds)
        {
            if (rng.NextDouble() < 0.3)
                LastPlayedAt[id] = end - TimeSpan.FromDays(90) * rng.NextDouble();
        }
    }

    private ShortArtist[] PickArtists(Random rng)
    {
        var count = rng.NextDouble() < 0.15 ? rng.Next(2, 4) : 1;
        return [.. Enumerable.Range(0, count).Select(_ => ToShort(Artists[rng.Next(Artists.Length)])).DistinctBy(a => a.Id)];
    }

    private static ShortArtist ToShort(Artist a) => new(a.Id, a.Name);

    /// <summary>Deterministic GUID-shaped IDs, so things look like they do with Jellyfin and stay stable across runs.</summary>
    private static string Id(short kind, int index) => new Guid(index, kind, 0, 0xFA, 0x4E, 0, 0, 0, 0, 0, 0).ToString();

    private static string ShareUrl(string kind, string id) => $"https://fake.invalid/{kind}/{id}";

    private ImageSet Image(string label, int hue, bool round)
    {
        if (!Options.Images)
            return new(null, null);

        var initials = string.Concat(label.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.IsLetterOrDigit(w[0]) ? w[0].ToString().ToUpperInvariant() : ""));
        var hue2 = (hue + 40) % 360;
        var shape = round
            ? """<circle cx="150" cy="150" r="150" fill="url(#g)"/>"""
            : """<rect width="300" height="300" fill="url(#g)"/>""";

        var svg =
            $"""<svg xmlns="http://www.w3.org/2000/svg" width="300" height="300" viewBox="0 0 300 300"><defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="hsl({hue},70%,55%)"/><stop offset="1" stop-color="hsl({hue2},60%,25%)"/></linearGradient></defs>{shape}<text x="150" y="185" font-size="110" font-family="sans-serif" font-weight="bold" text-anchor="middle" fill="rgba(255,255,255,0.85)">{System.Security.SecurityElement.Escape(initials)}</text></svg>""";

        var url = "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
        return new(url, url);
    }

    /// <summary>
    /// Returns one page of <paramref name="items"/>, waiting <see cref="FakeLibraryOptions.LatencyMs"/> first like a remote server would.
    /// </summary>
    private async Task<PageWithTotal<T>> Page<T>(IReadOnlyList<T> items, string what, int offset, int limit, CancellationToken cancellationToken)
    {
        Logger.LogDebug("Fetching {What} starting at {Offset} with limit {Limit}", what, offset, limit);
        await Latency(cancellationToken);

        var start = Math.Clamp(offset, 0, items.Count);
        var count = Math.Clamp(limit, 0, items.Count - start);
        return new(items.Skip(start).Take(count).ToArray(), items.Count);
    }

    /// <summary>Waits <see cref="FakeLibraryOptions.LatencyMs"/>, or just yields when there's no latency so callers still see an async boundary.</summary>
    private async Task Latency(CancellationToken cancellationToken)
    {
        if (Options.LatencyMs > 0)
            await Task.Delay(Options.LatencyMs, cancellationToken);
        else
            await Task.Yield();
    }

    public Task<PageWithTotal<Album>> GetAllAlbums(int offset, int limit, CancellationToken cancellationToken = default) => Page(Albums, "all albums", offset, limit, cancellationToken);
    public Task<PageWithTotal<Song>> GetAllSongs(int offset, int limit, CancellationToken cancellationToken = default) => Page(Songs, "all songs", offset, limit, cancellationToken);
    public Task<PageWithTotal<Artist>> GetAllArtists(int offset, int limit, CancellationToken cancellationToken = default) => Page(Artists, "all artists", offset, limit, cancellationToken);

    public Task<PageWithTotal<Playlist>> GetAllPlaylists(int offset, int limit, CancellationToken cancellationToken = default)
    {
        Playlist[] snapshot;
        lock (PlaylistsLock)
            snapshot = [.. Playlists.Values.Select(p => p.Playlist)];
        return Page(snapshot, "all playlists", offset, limit, cancellationToken);
    }

    public async Task<Album?> GetAlbum(string id, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);
        return AlbumsById.GetValueOrDefault(id);
    }

    public async Task<Song?> GetSong(string id, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);
        return SongsById.GetValueOrDefault(id);
    }

    public async Task<Artist?> GetArtist(string id, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);
        return ArtistsById.GetValueOrDefault(id);
    }

    public async Task<Playlist?> GetPlaylist(string id, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);
        lock (PlaylistsLock)
            return Playlists.TryGetValue(id, out var p) ? p.Playlist : null;
    }

    public Task<PageWithTotal<Album>> GetArtistAlbums(string artistID, int offset, int limit, CancellationToken cancellationToken = default)
        => Page(ArtistAlbums.TryGetValue(artistID, out var albums) ? albums : [], $"artist {artistID} albums", offset, limit, cancellationToken);

    public Task<PageWithTotal<Song>> GetContainerSongs(string containerID, int offset, int limit, CancellationToken cancellationToken = default)
    {
        var what = $"container {containerID} songs";
        if (AlbumSongs.TryGetValue(containerID, out var tracks))
            return Page(tracks, what, offset, limit, cancellationToken);

        lock (PlaylistsLock)
        {
            if (Playlists.TryGetValue(containerID, out var p))
                return Page(p.Items.Select(i => i.Song).ToArray(), what, offset, limit, cancellationToken);
        }

        return Page(Array.Empty<Song>(), what, offset, limit, cancellationToken);
    }

    public Task<PageWithTotal<PlaylistItem>> GetPlaylistItems(string playlistID, int offset, int limit, CancellationToken cancellationToken = default)
    {
        PlaylistItem[] items;
        lock (PlaylistsLock)
            items = Playlists.TryGetValue(playlistID, out var p) ? p.Items : [];
        return Page(items, $"playlist {playlistID} items", offset, limit, cancellationToken);
    }

    public async Task DeletePlaylists(IEnumerable<string> ids, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);
        lock (PlaylistsLock)
        {
            foreach (var id in ids)
                Playlists.Remove(id);
        }
    }

    public async Task<AudioStream> GetAudioStream(string songID, AudioFormat[]? supportedFormats, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);
        return new(new MemoryStream(ToneBytes.Value, writable: false), new(AudioContainer.OGG, AudioCodec.Vorbis, 48000));
    }

    private const string SectionMostPlayed = "most-played";
    private const string SectionRecentlyAdded = "recently-added";
    private const string SectionContinueListening = "continue-listening";

    public async Task<IReadOnlyCollection<ILibraryProvider.HomeScreenSection>> GetHomeScreenSections()
    {
        await Latency(default);
        return
        [
            new(SectionMostPlayed, "Most played"),
            new(SectionRecentlyAdded, "Recently added"),
            new(SectionContinueListening, "Continue listening"),
        ];
    }

    public async Task<IReadOnlyCollection<LibraryItem>> GetHomeScreenSectionItems(string sectionId, int limit)
    {
        await Latency(default);

        // Stable per section, but different between sections
        var rng = new Random(HashCode.Combine(Options.Seed, sectionId));

        return sectionId switch
        {
            SectionMostPlayed => [.. Pick(rng, Albums, limit).Select(a => (LibraryItem)a)],
            SectionRecentlyAdded => [.. Albums.Reverse().Take(limit).Select(a => (LibraryItem)a)],
            SectionContinueListening => [.. Pick(rng, Songs, limit).Select(s => (LibraryItem)s)],
            _ => throw new ArgumentException($"Unknown home screen section ID: {sectionId}", nameof(sectionId)),
        };
    }

    private static IEnumerable<T> Pick<T>(Random rng, T[] from, int count) =>
        from.Length == 0 ? [] : Enumerable.Range(0, Math.Min(count, from.Length)).Select(_ => from[rng.Next(from.Length)]).Distinct();

    public async Task<IReadOnlyCollection<SongWithPlayCount>> GetMostPlayedArtistSongs(string artistId, int limit, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);

        if (!ArtistSongIndexes.TryGetValue(artistId, out var indexes))
            return [];

        return [.. indexes
            .OrderByDescending(i => PlayCounts[i])
            .Take(Math.Max(limit, 0))
            .Select(i => new SongWithPlayCount(Songs[i], PlayCounts[i]))];
    }

    public Task<PageWithTotal<LibraryItem>> GetSidebarItems(SidebarQueryOptions options, int offset, int limit, CancellationToken cancellationToken)
    {
        IEnumerable<(LibraryItem Item, string Id, string Name)> AlbumItems() => Albums.Select(a => ((LibraryItem)a, a.Id, a.Title));
        IEnumerable<(LibraryItem Item, string Id, string Name)> SongItems() => Songs.Select(s => ((LibraryItem)s, s.Id, s.Title));
        IEnumerable<(LibraryItem Item, string Id, string Name)> ArtistItems() => Artists.Select(a => ((LibraryItem)a, a.Id, a.Name));
        IEnumerable<(LibraryItem Item, string Id, string Name)> PlaylistItems()
        {
            Playlist[] snapshot;
            lock (PlaylistsLock)
                snapshot = [.. Playlists.Values.Select(p => p.Playlist)];
            return snapshot.Select(p => ((LibraryItem)p, p.Id, p.Title));
        }

        // Like Jellyfin: albums, playlists and artists unless a kind is asked for
        var items = options.OnlyKind switch
        {
            LibraryItemKind.Album => AlbumItems(),
            LibraryItemKind.Song => SongItems(),
            LibraryItemKind.Playlist => PlaylistItems(),
            LibraryItemKind.Artist => ArtistItems(),
            null => AlbumItems().Concat(PlaylistItems()).Concat(ArtistItems()),
            _ => throw new ArgumentException($"Unknown library item kind: {options.OnlyKind}", nameof(options)),
        };

        if (!string.IsNullOrWhiteSpace(options.Query))
            items = items.Where(i => i.Name.Contains(options.Query.Trim(), StringComparison.OrdinalIgnoreCase));

        var byName = StringComparer.InvariantCultureIgnoreCase;
        var sorted = options.SortOrder switch
        {
            // Never played items (MinValue) end up last
            SidebarQuerySortOrder.Recents => items.OrderByDescending(i => LastPlayedAt.GetValueOrDefault(i.Id)).ThenBy(i => i.Name, byName),
            SidebarQuerySortOrder.RecentlyAdded => items.OrderByDescending(i => AddedAt.GetValueOrDefault(i.Id)).ThenBy(i => i.Name, byName),
            SidebarQuerySortOrder.Alphabetical => items.OrderBy(i => i.Name, byName),
            _ => throw new ArgumentException($"Unknown sort order: {options.SortOrder}", nameof(options)),
        };

        return Page(sorted.Select(i => i.Item).ToArray(), "sidebar items", offset, limit, cancellationToken);
    }

    public async Task<string> CreatePlaylist(string name, IEnumerable<string> initialSongs, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);
        var items = ToNewItems(initialSongs);

        lock (PlaylistsLock)
        {
            var index = NextPlaylistIndex++;
            var playlistId = Id(4, index);
            var playlist = new Playlist(playlistId, name, 0, 0, null, Image(name, index * 37 % 360, round: false), ShareUrl("playlist", playlistId));
            Playlists[playlistId] = (WithItemCount(playlist, items), items);
            AddedAt[playlistId] = DateTime.UtcNow;
            Logger.LogInformation("Created fake playlist {Name} ({Id}) with {Count} songs", name, playlistId, items.Length);
            return playlistId;
        }
    }

    public async Task MovePlaylistItem(string playlistId, string itemId, int toIndex, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);
        lock (PlaylistsLock)
        {
            var (playlist, items) = GetPlaylistOrThrow(playlistId);
            var from = Array.FindIndex(items, i => i.ItemID == itemId);
            if (from < 0)
                throw new ArgumentException($"Playlist {playlistId} has no item {itemId}", nameof(itemId));

            var list = items.ToList();
            var item = list[from];
            list.RemoveAt(from);
            list.Insert(Math.Clamp(toIndex, 0, list.Count), item);
            Playlists[playlistId] = (playlist, [.. list]);
        }
    }

    public async Task RemovePlaylistItems(string playlistId, IEnumerable<string> itemIds, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);
        var toRemove = itemIds.ToHashSet();
        lock (PlaylistsLock)
        {
            var (playlist, items) = GetPlaylistOrThrow(playlistId);
            PlaylistItem[] remaining = [.. items.Where(i => !toRemove.Contains(i.ItemID))];
            Playlists[playlistId] = (WithItemCount(playlist, remaining), remaining);
        }
    }

    public async Task AddPlaylistItems(string playlistId, IEnumerable<string> itemIds, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);
        var newItems = ToNewItems(itemIds);
        lock (PlaylistsLock)
        {
            var (playlist, items) = GetPlaylistOrThrow(playlistId);
            PlaylistItem[] all = [.. items, .. newItems];
            Playlists[playlistId] = (WithItemCount(playlist, all), all);
        }
    }

    /// <summary>Must be called while holding <see cref="PlaylistsLock"/>.</summary>
    private (Playlist Playlist, PlaylistItem[] Items) GetPlaylistOrThrow(string playlistId) =>
        Playlists.TryGetValue(playlistId, out var p) ? p : throw new ArgumentException($"Unknown playlist ID: {playlistId}", nameof(playlistId));

    private static Playlist WithItemCount(Playlist playlist, PlaylistItem[] items) =>
        playlist with { SongCount = items.Length, TotalSeconds = items.Length * ToneSeconds };

    /// <summary>Makes playlist items with fresh unique item IDs for the given song IDs.</summary>
    private PlaylistItem[] ToNewItems(IEnumerable<string> songIds) =>
    [
        .. songIds.Select(id => new PlaylistItem(
            SongsById.TryGetValue(id, out var song) ? song : throw new ArgumentException($"Unknown song ID: {id}", nameof(songIds)),
            $"new-{Interlocked.Increment(ref NextItemId)}"
        ))
    ];

    // Generated items have no MusicBrainz IDs (Guid.Empty), so these only match if real-looking IDs are added later
    public async Task<string?> GetArtistIdFromMbid(Guid mbId, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);
        return mbId == Guid.Empty ? null : Artists.FirstOrDefault(a => a.MBArtistID == mbId)?.Id;
    }

    public async Task<string?> GetAlbumIdFromMbid(Guid mbId, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);
        return mbId == Guid.Empty ? null : Albums.FirstOrDefault(a => a.MBReleaseGroupID == mbId)?.Id;
    }

    // The in-memory library is the "server", so there's no cache to clear. Playlist edits are kept.
    public void Reload() => Logger.LogDebug("Reload requested; fake library has no caches to clear");

    public Task<PageWithTotal<LibraryItem>> Search(string query, IReadOnlySet<LibraryItemKind> includeKinds, int offset, int limit, CancellationToken cancellationToken = default)
    {
        var term = query.Trim();
        if (includeKinds.Count == 0 || term.Length == 0)
            return Page(Array.Empty<LibraryItem>(), "search results", offset, limit, cancellationToken);

        var matches = new List<(LibraryItem Item, string Name)>();
        void AddMatches<T>(LibraryItemKind kind, IEnumerable<T> source, Func<T, string> name, Func<T, LibraryItem> toItem)
        {
            if (includeKinds.Contains(kind))
                matches.AddRange(source.Where(x => name(x).Contains(term, StringComparison.OrdinalIgnoreCase)).Select(x => (toItem(x), name(x))));
        }

        AddMatches(LibraryItemKind.Artist, Artists, a => a.Name, a => a);
        AddMatches(LibraryItemKind.Album, Albums, a => a.Title, a => a);
        AddMatches(LibraryItemKind.Song, Songs, s => s.Title, s => s);
        Playlist[] playlists;
        lock (PlaylistsLock)
            playlists = [.. Playlists.Values.Select(p => p.Playlist)];
        AddMatches(LibraryItemKind.Playlist, playlists, p => p.Title, p => p);

        // Exact matches first, then names starting with the term, then the rest, each by name
        var sorted = matches
            .OrderBy(m => m.Name.Equals(term, StringComparison.OrdinalIgnoreCase) ? 0 : m.Name.StartsWith(term, StringComparison.OrdinalIgnoreCase) ? 1 : 2)
            .ThenBy(m => m.Name, StringComparer.InvariantCultureIgnoreCase)
            .Select(m => m.Item)
            .ToArray();

        return Page(sorted, $"search results for \"{term}\"", offset, limit, cancellationToken);
    }

    public async Task<Lyrics?> GetLyrics(string songId, CancellationToken cancellationToken = default)
    {
        await Latency(cancellationToken);
        if (!SongsById.ContainsKey(songId))
            return null;

        // Made on demand rather than stored for every song. Seeded with the song's index, which is the first part of its ID.
        var songIndex = BitConverter.ToInt32(Guid.Parse(songId).ToByteArray());
        var rng = new Random(Options.Seed ^ 0x4C595243 ^ songIndex);
        var names = new NameGenerator(rng, Options.WeirdNameChance);

        // A fifth of songs have no lyrics, another fifth have unsynchronized ones, and the rest are synchronized
        var kind = rng.NextDouble();
        if (kind < 0.2)
            return null;

        var lines = new List<string>();
        // Verses of four lines separated by an empty one
        void AddLine() => lines.Add(lines.Count % 5 == 4 ? "" : names.LyricLine());

        if (kind < 0.4)
        {
            var count = rng.Next(20, 61);
            while (lines.Count < count)
                AddLine();
            return new([.. lines], null);
        }

        var timestamps = new List<float>();
        for (var time = 0.5f + rng.NextSingle() * 2; time < ToneSeconds - 0.5f; time += 0.6f + rng.NextSingle() * 1.4f)
        {
            AddLine();
            timestamps.Add(time);
        }
        return new([.. lines], [.. timestamps]);
    }
}
