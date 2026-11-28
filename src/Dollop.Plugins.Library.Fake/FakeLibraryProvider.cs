using System.Diagnostics;
using System.Runtime.CompilerServices;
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
    private readonly Dictionary<string, Song[]> AlbumSongs = [];

    private readonly Lock PlaylistsLock = new();
    private readonly Dictionary<string, (Playlist Playlist, PlaylistItem[] Items)> Playlists = [];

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
            Artists[i] = new(Id(1, i), Guid.Empty, name, Image(name, rng.Next(360), round: true));
        }

        // Spread songs over albums unevenly, like a real library: most albums ~10 tracks, a few huge ones, some singles
        var songsPerAlbum = new int[options.Albums];
        for (int s = 0; s < options.Songs; s++)
        {
            var a = rng.NextDouble() < 0.02 ? rng.Next(Math.Min(options.Albums, 50)) : rng.Next(options.Albums);
            songsPerAlbum[a]++;
        }

        Albums = new Album[options.Albums];
        Songs = new Song[options.Songs];
        int songIndex = 0;
        for (int a = 0; a < Albums.Length; a++)
        {
            var albumArtists = PickArtists(rng);
            var title = $"{a + 1}. {names.AlbumTitle()}";
            var albumId = Id(2, a);
            var image = Image(title, rng.Next(360), round: false);

            var tracks = new Song[songsPerAlbum[a]];
            for (int t = 0; t < tracks.Length; t++)
            {
                // Occasional featured artist on a track
                var trackArtists = rng.NextDouble() < 0.1 ? [.. albumArtists, ToShort(Artists[rng.Next(Artists.Length)])] : albumArtists;
                tracks[t] = Songs[songIndex] = new(Id(3, songIndex), Guid.Empty, names.SongTitle(), trackArtists, albumId, ToneSeconds, image);
                songIndex++;
            }

            AlbumSongs[albumId] = tracks;
            Albums[a] = new(albumId, Guid.Empty, title, albumArtists, rng.Next(1960, 2027), tracks.Length * ToneSeconds, tracks.Length, image);
        }

        for (int p = 0; p < options.Playlists && Songs.Length > 0; p++)
        {
            var size = rng.Next(1, options.PlaylistSize * 2 + 1);
            var items = new PlaylistItem[size];
            for (int i = 0; i < size; i++)
                items[i] = new(Songs[rng.Next(Songs.Length)], $"{p}-{i}");

            var title = $"{p + 1}. {names.PlaylistTitle()}";
            var playlistId = Id(4, p);
            Playlists[playlistId] = (
                new(playlistId, title, size * ToneSeconds, size, rng.NextDouble() < 0.5 ? names.Sentence() : null, Image(title, rng.Next(360), round: false)),
                items
            );
        }

        Logger.LogInformation("Generated fake library with {Artists} artists, {Albums} albums, {Songs} songs and {Playlists} playlists in {Elapsed}ms",
            Artists.Length, Albums.Length, Songs.Length, Playlists.Count, sw.ElapsedMilliseconds);
    }

    private ShortArtist[] PickArtists(Random rng)
    {
        var count = rng.NextDouble() < 0.15 ? rng.Next(2, 4) : 1;
        return [.. Enumerable.Range(0, count).Select(_ => ToShort(Artists[rng.Next(Artists.Length)])).DistinctBy(a => a.Id)];
    }

    private static ShortArtist ToShort(Artist a) => new(a.Id, a.Name);

    /// <summary>Deterministic GUID-shaped IDs, so things look like they do with Jellyfin and stay stable across runs.</summary>
    private static string Id(short kind, int index) => new Guid(index, kind, 0, 0xFA, 0x4E, 0, 0, 0, 0, 0, 0).ToString();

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
    /// Yields items in pages, waiting <see cref="FakeLibraryOptions.LatencyMs"/> before each page like a remote server would.
    /// An empty collection still costs one request.
    /// </summary>
    private async IAsyncEnumerable<T> Paged<T>(IReadOnlyList<T> items, string what, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        int cursor = 0;
        do
        {
            Logger.LogDebug("Fetching {What} starting at {Cursor}", what, cursor);
            await Latency(cancellationToken);

            var end = Math.Min(cursor + Options.PageSize, items.Count);
            for (int i = cursor; i < end; i++)
                yield return items[i];

            cursor += Options.PageSize;
        } while (cursor < items.Count);
    }

    /// <summary>Waits <see cref="FakeLibraryOptions.LatencyMs"/>, or just yields when there's no latency so callers still see an async boundary.</summary>
    private async Task Latency(CancellationToken cancellationToken)
    {
        if (Options.LatencyMs > 0)
            await Task.Delay(Options.LatencyMs, cancellationToken);
        else
            await Task.Yield();
    }

    public IAsyncEnumerable<Album> GetAllAlbums(CancellationToken cancellationToken = default) => Paged(Albums, "all albums", cancellationToken);
    public IAsyncEnumerable<Song> GetAllSongs(CancellationToken cancellationToken = default) => Paged(Songs, "all songs", cancellationToken);
    public IAsyncEnumerable<Artist> GetAllArtists(CancellationToken cancellationToken = default) => Paged(Artists, "all artists", cancellationToken);

    public IAsyncEnumerable<Playlist> GetAllPlaylists(CancellationToken cancellationToken = default)
    {
        Playlist[] snapshot;
        lock (PlaylistsLock)
            snapshot = [.. Playlists.Values.Select(p => p.Playlist)];
        return Paged(snapshot, "all playlists", cancellationToken);
    }

    public IAsyncEnumerable<Song> GetContainerSongs(string containerID, CancellationToken cancellationToken = default)
    {
        if (AlbumSongs.TryGetValue(containerID, out var tracks))
            return Paged(tracks, $"container {containerID} songs", cancellationToken);

        lock (PlaylistsLock)
        {
            if (Playlists.TryGetValue(containerID, out var p))
                return Paged(p.Items.Select(i => i.Song).ToArray(), $"container {containerID} songs", cancellationToken);
        }

        return Paged(Array.Empty<Song>(), $"container {containerID} songs", cancellationToken);
    }

    public IAsyncEnumerable<PlaylistItem> GetPlaylistItems(string playlistID, CancellationToken cancellationToken = default)
    {
        PlaylistItem[] items;
        lock (PlaylistsLock)
            items = Playlists.TryGetValue(playlistID, out var p) ? p.Items : [];
        return Paged(items, $"playlist {playlistID} items", cancellationToken);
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
}
