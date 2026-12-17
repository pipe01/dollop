# Dollop.Plugins.Library.Fake

> [!NOTE]
> This plugin was AI-generated. It's a testing tool and hasn't had the same scrutiny as the rest of the codebase.

A library plugin that generates a fake music library, used for testing performance and UI edge cases (huge libraries, slow servers, long or unusual names) without needing a real server.

## Usage

Add a connection with a `fake://` URL. Options go in the query string:

```
fake://local?artists=5000&albums=20000&songs=200000&playlists=200&latency=50
```

| Option         | Default        | Description                                  |
| -------------- | -------------- | -------------------------------------------- |
| `seed`         | `1`            | Random seed; same seed gives same library    |
| `songs`        | `100000`       | Number of songs                              |
| `albums`       | `songs / 10`   | Number of albums                             |
| `artists`      | `albums / 4`   | Number of artists                            |
| `playlists`    | `50`           | Number of playlists                          |
| `playlistSize` | `100`          | Average songs per playlist (1 to 2× this)    |
| `bigPlaylists` | `5`            | Extra large playlists, added after the rest  |
| `bigPlaylistSize` | `5000`      | Max songs in a large playlist; the first one has exactly this many, the rest between a fifth of it and this |
| `bigArtists`   | `3`            | Artists that get extra albums on top of their normal ones (the first N artists) |
| `bigArtistAlbums` | `300`       | Extra albums for a big artist; the first one gets exactly this many, the rest between a fifth of it and this |
| `latency`      | `0`            | Simulated latency per request, in ms         |
| `weird`        | `0.05`         | Chance (0–1) of an unusual/long name or lyric line |
| `images`       | on             | Set to `0` to disable cover art              |

## Play counts

Each song gets a fake play count, fixed for a given seed. Most songs have few plays and a handful have many (up to ~500), so an artist's most played songs look like a real listening history.

## Lyrics

Lyrics are generated when requested and fixed for a given seed, without changing the rest of the library. About a fifth of songs have no lyrics, another fifth have unsynchronized lyrics (20–60 lines), and the rest have synchronized lyrics with timestamps spread over the song's 20 seconds. Every fifth line is empty, to separate verses.

Unknown song IDs return no lyrics.

## Artist albums

An artist's albums are the albums where they're an album artist, like Jellyfin's `AlbumArtistIds` filter. Albums where they're only featured on a track aren't included.

The first `bigArtists` artists also get hundreds of extra albums (1–12 tracks each), for testing artist pages with lots of albums. These are generated last with their own seed, so they don't change the rest of the library. Their names and IDs are logged at startup.

## Sidebar

The sidebar query works like Jellyfin's: albums, playlists and artists by default (or just one kind, songs included, when a kind is given), filtered by a case-insensitive substring match on the name.

The sort orders use fake dates, fixed for a given seed and generated with their own seed so they don't change the rest of the library:

- **Recently added**: albums were added in the order they were generated (matching the home screen's "Recently added" section), songs with their album, and artists with their first album. Playlists and artists that are only featured on tracks get a random date.
- **Recents**: about a third of all items were played at a random time in the last 90 days. Items that were never played come last, sorted by name.

## Search

Search matches artists, albums, songs and playlists of the requested kinds by a case-insensitive substring of the name. Exact matches come first, then names starting with the term, then the rest, each sorted by name. An empty term or no kinds returns nothing.

## MusicBrainz IDs and reload

Generated items have no MusicBrainz IDs, so looking up an artist or album by MBID (used by the Lidarr finder) always returns nothing.

Reloading does nothing: the in-memory library is the "server", so there's no cache to clear, and playlist edits are kept.

## Share URLs

Artists, albums, songs and playlists get a fake share URL like `https://fake.invalid/album/<id>`. It doesn't point anywhere real (`.invalid` is a reserved domain).

## Editing playlists

Playlists can be created, deleted, and have songs added, removed and moved. Changes only live in memory and are lost on restart.

- New playlists get the next playlist ID after the generated ones, and count as added now for the sidebar's "Recently added" order.
- Songs added after generation get item IDs like `new-<n>`, so the same song can appear in a playlist more than once and each copy can still be moved or removed on its own.
- Unknown playlist, item or song IDs throw an `ArgumentException`.
