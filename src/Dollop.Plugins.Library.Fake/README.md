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
| `weird`        | `0.05`         | Chance (0–1) of an unusual/long name         |
| `images`       | on             | Set to `0` to disable cover art              |

## Play counts

Each song gets a fake play count, fixed for a given seed. Most songs have few plays and a handful have many (up to ~500), so an artist's most played songs look like a real listening history.

## Artist albums

An artist's albums are the albums where they're an album artist, like Jellyfin's `AlbumArtistIds` filter. Albums where they're only featured on a track aren't included.

The first `bigArtists` artists also get hundreds of extra albums (1–12 tracks each), for testing artist pages with lots of albums. These are generated last with their own seed, so they don't change the rest of the library. Their names and IDs are logged at startup.

## Share URLs

Artists, albums, songs and playlists get a fake share URL like `https://fake.invalid/album/<id>`. It doesn't point anywhere real (`.invalid` is a reserved domain).
