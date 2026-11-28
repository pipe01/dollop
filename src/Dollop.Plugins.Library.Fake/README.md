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
| `playlistSize` | `100`          | Songs per playlist                           |
| `pageSize`     | `100`          | Items returned per page                      |
| `latency`      | `0`            | Simulated latency per request, in ms         |
| `weird`        | `0.05`         | Chance (0–1) of an unusual/long name         |
| `images`       | on             | Set to `0` to disable cover art              |
