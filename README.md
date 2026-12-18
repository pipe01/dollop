<p align="center">
<img src="/assets/icon.svg" width="100">
<h1 align="center">dollop</h1>
</p>

<p align="center">
  <a href="https://github.com/pipe01/dollop/actions/workflows/build.yml"><img src="https://github.com/pipe01/dollop/actions/workflows/build.yml/badge.svg" alt="Build"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/pipe01/dollop" alt="License"></a>
  <a href="https://github.com/pipe01/dollop/releases/latest"><img src="https://img.shields.io/github/v/release/pipe01/dollop" alt="Release"></a>
  <img src="https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet" alt=".NET 11">
</p>
<p align="center">Extendable music player with built-in support for Jellyfin libraries.</p>

# About

Dollop is a cross-platform desktop music player that aims to reproduce the same minimalistic UI you're already used to,
but with your data and the ability to extend it with plugins. It comes with built-in support for Jellyfin libraries,
but you can also extend it to play local files or stream from other sources.

![Home page screenshot](docs/screenshots/home.webp)

# Features

* Same good old interface you're already familiar with
* Jellyfin library support
* Music discovery through Lidarr: find new artists and albums, monitor and download them without leaving the player
* A lightweight "native" app, it uses the system web view instead of bundling a browser engine like Electron does
* Plugin API for adding music sources, interfaces or audio backends
* Self-contained builds for Linux (x64 and ARM64), Windows and macOS (Apple Silicon)
    * macOS builds are not supported and they have not been tested *at all* (I don't even know if it launches), use at your own risk
* On Linux: MPRIS and media keys support
* On Windows: System Media Transport Controls (SMTC) and media keys support
* Synchronized lyrics support, including showing furigana on Japanese text

## AI usage

I use AI mainly as a research tool with some code gen sprinkled around, I'd say about 90-95% of the code in this project
has been written by hand. I also sometimes use it to generate documentation (such as parts of this README), but I heavily tweak the output.

# Installation

Prebuilt, self-contained builds for each platform are attached to every [release](https://github.com/pipe01/dollop/releases):

| Platform       | Download                     |
| -------------- | ---------------------------- |
| Linux x64      | `dollop-linux-x64.tar.gz`    |
| Linux ARM64    | `dollop-linux-arm64.tar.gz`  |
| Windows x64    | `dollop-win-x64.zip`         |
| macOS (Apple)  | `dollop-osx-arm64.tar.gz`    |

Extract the archive anywhere and run the `Dollop` executable. You don't need to install .NET separately.

Flatpak releases on Linux are planned.

# Usage

On first launch you'll be asked to connect to a server. Pick the server software (currently only Jellyfin), enter its base URL, choose an
authentication method and log in. Your library will load once you're connected.

Dollop stores its files in the usual places for each OS:

| What     | Linux                                   | Windows                     | macOS                            |
| -------- | --------------------------------------- | --------------------------- | -------------------------------- |
| Settings | `~/.config/dollop/settings.json`        | `%APPDATA%\dollop`          | `~/Library/Application Support/dollop` |
| Cache    | `$XDG_CACHE_HOME/dollop` or `~/.cache/dollop` | `%LOCALAPPDATA%\dollop` | `~/Library/Caches/dollop`        |
| Logs     | `$XDG_STATE_HOME/dollop/logs` or `~/.local/state/dollop/logs` | `%LOCALAPPDATA%\dollop\logs` | `~/Library/Logs/dollop` |

Use `--log-level` (e.g. `--log-level debug`) to control how much is printed to the console.

# Discovery

Besides playing your library, Dollop can help you find music you don't have yet. Discovery is supported by a separate "finder"
connection, currently only [Lidarr](https://lidarr.audio) is built-in.

To set it up, click the Discovery tab in the top bar or search for something in the top search bar and click **Configure Discovery** below the results,
then enter your Lidarr URL and API key (found in Lidarr under Settings > General). Once you're connected:

* **Search** results include artists and albums from Lidarr that aren't in your library yet, listed below your library's results.
* **Discovery mode**, which you can switch to from the top bar, lists every artist Lidarr tracks. Each artist shows how much of
  their discography you already have, and a warning if they aren't in your library at all.
* **Artist pages** list the artist's whole discography as seen on Lidarr. You can monitor or unmonitor each album from there.
* **Album pages** show the tracklist with what's already downloaded and in what quality, along with the available releases, genres,
  ratings and external links. From there you can monitor the album, tell Lidarr to search for downloads, or jump to the album in
  your library or in Lidarr.
* **Downloads** in progress appear with their progress, stage and any warnings or errors Lidarr reports.

Anything that also exists in your library is matched by its MusicBrainz ID, so you can jump between the discovery and library
versions of an artist or album.

> [!NOTE]
> Discovery isn't meant to replace Lidarr's web UI. It covers the everyday tasks of finding and grabbing music, but it won't have every
> Lidarr feature. For things like managing indexers, download clients, quality profiles or import issues, use Lidarr itself.

# Plugins

Almost everything in Dollop is a plugin, including the UI, the music sources and the audio output. On startup, Dollop scans the `plugins`
folder next to its executable and loads any plugin it finds there.

| Plugin                                 | Type         | Description                                                  |
| -------------------------------------- | ------------ | ------------------------------------------------------------ |
| `Dollop.Plugins.Interface.Desktop`     | Interface    | The desktop UI, a Vue app running in a native web view       |
| `Dollop.Plugins.Interface.MPRIS`       | Interface    | MPRIS integration and media keys (Linux only)                |
| `Dollop.Plugins.Interface.SMTC`        | Interface    | System Media Transport Controls integration (Windows only)   |
| `Dollop.Plugins.Library.Jellyfin`      | Library      | Plays music from a Jellyfin server                           |
| `Dollop.Plugins.Library.Fake`          | Library      | Fake library for testing large libraries (Debug builds only) |
| `Dollop.Plugins.Finder.Lidarr`         | Finder       | Music discovery and downloads through a Lidarr server        |
| `Dollop.Plugins.AudioPlayer.Miniaudio` | Audio player | Audio output using [miniaudio](https://miniaud.io)           |

## Writing a plugin

1. Create a class library under `src/` named `Dollop.Plugins.<Type>.<Name>`. The main project picks up every
   `Dollop.Plugins.*` project automatically.
2. Import `Plugin.props` in the `.csproj`, which references `Dollop.API` and sets the project up for dynamic loading:
   ```xml
   <Import Project="../Plugin.props" />
   ```
3. Implement `Dollop.API.IPlugin`. You can add CLI commands in `AddCommands`, register services (e.g. an `IConnection` or
   `IAudioPlayer`) in `OnRegister`, and do any setup that needs the built host in `OnBuilt`.

See the existing plugins for examples. You can also feed the [docs/plugin-development-ai.md](/docs/plugin-development-ai.md) file to
your slopbot of preference.

# Building from source

Requirements:

* [.NET SDK 11](https://dotnet.microsoft.com/download)
* [Node.js](https://nodejs.org) 24 and [pnpm](https://pnpm.io)
* [just](https://github.com/casey/just) (optional, for the helper recipes)

```sh
git clone https://github.com/pipe01/dollop.git
cd dollop
pnpm --dir src/Dollop.Plugins.Interface.Desktop/Frontend install
```

To produce a release build for your platform:

```sh
dotnet publish src/Dollop -c Release -r linux-x64 --self-contained -o out
```

Replace `linux-x64` with `linux-arm64`, `win-x64` or `osx-arm64` as needed. The frontend is built and embedded automatically, and
the plugins are placed in `out/plugins`.

# Development

In Debug builds the desktop UI loads the frontend from the Vite dev server instead of embedding it, so run both on different terminals:

```sh
just frontend-dev            # Vite dev server on localhost:1420
dotnet run --project src/Dollop
```

Debug builds also include `Dollop.Plugins.Library.Fake`, a fake library for testing with very large libraries. It isn't shipped
in release builds.

Useful `just` recipes:

* `just ts-gen`: regenerates the frontend's TypeScript RPC types (`rpc.generated.ts`) from the backend controllers. Run this after
  changing a controller.
* `just fix-usings`: removes unused `using`s. CI fails if there are any left.

Warnings are treated as errors, so make sure the solution builds cleanly before opening a PR.

## Project layout

```
src/
├── Dollop/          The main app: plugin loading, library, queue and player
├── Dollop.API/      Interfaces and models shared with plugins
└── Dollop.Plugins.* Built-in plugins
docs/                Architecture notes and diagrams
```

# License

Dollop is licensed under the [GNU General Public License v3.0](LICENSE).
