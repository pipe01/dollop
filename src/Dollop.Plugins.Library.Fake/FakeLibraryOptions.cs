using System.Web;

namespace Dollop.Plugins.Library.Fake;

/// <summary>
/// Shape of the generated library, parsed from the connection URL's query string.
/// Example: <c>fake://local?artists=5000&amp;albums=20000&amp;songs=200000&amp;playlists=200&amp;latency=50</c>
/// </summary>
internal record FakeLibraryOptions(
    int Seed,
    int Artists,
    int Albums,
    int Songs,
    int Playlists,
    int PlaylistSize,
    int BigPlaylists,
    int BigPlaylistSize,
    int BigArtists,
    int BigArtistAlbums,
    int LatencyMs,
    double WeirdNameChance,
    bool Images)
{
    public static FakeLibraryOptions Parse(string url)
    {
        var uri = new Uri(url);
        if (uri.Scheme != "fake")
            throw new ArgumentException("Fake library URLs must use the fake:// scheme", nameof(url));

        var q = HttpUtility.ParseQueryString(uri.Query);

        int Int(string key, int def) => int.TryParse(q[key], out var v) && v >= 0 ? v : def;
        double Dbl(string key, double def) => double.TryParse(q[key], System.Globalization.CultureInfo.InvariantCulture, out var v) ? Math.Clamp(v, 0, 1) : def;

        var songs = Int("songs", 100_000);
        var albums = Math.Max(1, Int("albums", Math.Max(1, songs / 10)));
        var artists = Math.Max(1, Int("artists", Math.Max(1, albums / 4)));

        return new(
            Seed: Int("seed", 1),
            Artists: artists,
            Albums: albums,
            Songs: songs,
            Playlists: Int("playlists", 50),
            PlaylistSize: Int("playlistSize", 100),
            BigPlaylists: Int("bigPlaylists", 5),
            BigPlaylistSize: Math.Max(1, Int("bigPlaylistSize", 5000)),
            BigArtists: Math.Min(artists, Int("bigArtists", 3)),
            BigArtistAlbums: Math.Max(1, Int("bigArtistAlbums", 300)),
            LatencyMs: Int("latency", 0),
            WeirdNameChance: Dbl("weird", 0.05),
            Images: q["images"] != "0"
        );
    }
}
