# Dollop plugin development guide (for AI assistants)

> **To the human:** paste this whole file into your AI assistant's context (or point it at this file), then describe the plugin you want. Everything below is written for the AI.

> **To the AI:** you are helping a user write a plugin for **Dollop**, an extendable desktop music player written in C# (.NET 11). This document is the authoritative summary of how plugins work. Read all of it before writing code. If the user's repository contains the Dollop source, prefer the real source files over this document when they disagree, and look at the existing plugins under `src/Dollop.Plugins.*` as reference implementations. Ask the user what they want the plugin to do if it is unclear, then pick the right extension point from section 4.

---

## 1. What a plugin is

- A plugin is a **.NET class library** (`net11.0`) that references `Dollop.API` and contains **exactly one public class implementing `Dollop.API.IPlugin`** with a **public parameterless constructor**.
- At startup Dollop scans `<dollop install dir>/plugins/*/` and loads every DLL whose **file name contains `Plugin`** (glob `*Plugin*.dll`). Each plugin gets its **own subfolder** and its own `AssemblyLoadContext`, so its private dependencies don't clash with other plugins.
- Plugins do almost all of their work through **Microsoft.Extensions dependency injection (DI)**: they register services in `OnRegister`, and Dollop's core (and other plugins) resolve them.
- Dollop itself has no UI, no library backend and no audio output. **All of those are plugins.** The ones shipped in this repo:

| Project | Kind | What it registers |
|---|---|---|
| `Dollop.Plugins.Library.Jellyfin` | Library backend | `IConnection<ILibraryProvider>` + an `IHostedService` that reports playback to Jellyfin |
| `Dollop.Plugins.Library.Fake` | Library backend (debug only) | `IConnection<ILibraryProvider>` that generates a fake library. **Best minimal example of a library plugin.** |
| `Dollop.Plugins.AudioPlayer.Miniaudio` | Audio output | `IAudioPlayer` (+ `ISampleAudioPlayer`) |
| `Dollop.Plugins.Interface.Desktop` | UI | `IHostedService` that opens a webview window (Vue frontend) |
| `Dollop.Plugins.Interface.Linux` | Integration (Linux) | `IHostedService` exposing the player over D-Bus/MPRIS. **Best minimal example of an "observe and control the player" plugin.** |

## 2. Lifecycle

`IPlugin` (in `src/Dollop.API/IPlugin.cs`):

```csharp
public interface IPlugin
{
    string ID { get; }                                  // unique, convention: the assembly name, e.g. "Dollop.Plugins.Library.Foo"
    void AddCommands(RootCommand command) { }           // 1. at app start, add System.CommandLine sub-commands
    void OnRegister(IServiceCollection services) { }    // 2. register your services in DI
    void OnBuilt(IHost host) { }                        // 3. after the DI container is built
}
```

Startup order (see `src/Dollop/Program.cs`):

1. Plugins are discovered and instantiated with `Activator.CreateInstance` (so: **no constructor injection in the plugin class itself**).
2. `AddCommands` is called on every plugin.
3. Core services are registered: `ISettingsFile`, `ISettingsSection<T>`, `IMediaCacheManager`, the built-in `IAudioDecoder` (OGG/Vorbis).
4. Each plugin instance is registered as a singleton `IPlugin`, then its `OnRegister` is called.
5. More core services are registered: `ILibrary`, `ISongQueue`, `IPlayer`, `JsonSerializerOptions` (camelCase).
6. The host is built, `OnBuilt` is called on every plugin, and the host runs (which starts all `IHostedService`s).

Rules that follow from this:

- Put long-running work (connecting to things, subscribing to the player, opening windows) in an **`IHostedService`** registered with `services.AddHostedService<T>()`. That gives you `StartAsync`/`StopAsync` and full constructor injection.
- `OnBuilt` is rarely needed. Use it only if you must grab the `IServiceProvider` outside of DI.
- Plugin load order is the order the filesystem enumerates folders. **Do not rely on it.**

## 3. Project setup

### 3a. Inside the Dollop repo (simplest; recommended)

Create `src/Dollop.Plugins.<Kind>.<Name>/Dollop.Plugins.<Kind>.<Name>.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <Import Project="../Plugin.props" />

  <ItemGroup>
    <!-- your own NuGet dependencies go here -->
  </ItemGroup>

</Project>
```

`Plugin.props` does the important plumbing for you:

```xml
<ProjectReference Include="...Dollop.API.csproj" Private="false" ExcludeAssets="runtime" />
<PackageReference Include="System.CommandLine" Version="3.0.0" ExcludeAssets="runtime" />
<PackageReference Include="System.Reactive" Version="7.0.0" ExcludeAssets="runtime" />
<EnableDynamicLoading>true</EnableDynamicLoading>
```

Then:

- Add the project to `Dollop.slnx`.
- That's it for building: `src/Dollop/Dollop.csproj` automatically picks up every `..\Dollop.Plugins.*\*.csproj` and publishes it into `plugins/<ProjectName>/` after each build of the main app. `dotnet run --project src/Dollop` will load your plugin.
- If the plugin only works on one OS or only in Debug, add a `<PluginProject Remove=... Condition=... />` line in `src/Dollop/Dollop.csproj` like the existing MPRIS/Fake entries.

Inherited from `src/Directory.Build.props`: `Nullable=enable`, `ImplicitUsings=enable`, **`TreatWarningsAsErrors=true`** (unused variables, nullable warnings, missing `await`, etc. all break the build), `InvariantGlobalization=true`.

### 3b. Outside the repo

Same thing by hand. The key requirements are:

- Reference `Dollop.API` (a project reference to a Dollop checkout, or the `Dollop.API.dll` from a Dollop build) with **`Private="false"` and `ExcludeAssets="runtime"`**, so your output does **not** contain its own copy of `Dollop.API.dll`. If it does, the `IPlugin` type won't match the host's and the plugin is silently skipped ("No plugin types found").
- Do the same (`ExcludeAssets="runtime"`) for `System.Reactive`, `System.CommandLine` and any `Microsoft.Extensions.*` package, because the host already loads those.
- Set `<EnableDynamicLoading>true</EnableDynamicLoading>` and `<TargetFramework>net11.0</TargetFramework>`.
- Name the assembly so it contains `Plugin` (e.g. `MyName.DollopPlugin.Foo`).
- Deploy: `dotnet publish -c Release --self-contained false -o <dollop dir>/plugins/<YourPluginName>/`.

### Dependency isolation, in short

Any assembly **the host has already loaded** (Dollop.API, Microsoft.Extensions.*, System.Reactive, System.CommandLine, Serilog, the BCL, and so on) is **shared**: your plugin always gets the host's copy and version. Anything else is loaded privately from your plugin folder, including native libraries resolved through your `.deps.json`. So bundle your own NuGet dependencies freely, but don't depend on a newer version of a shared one.

## 4. Extension points: pick one (or several)

All interfaces live in the `Dollop.API` namespace, in `src/Dollop.API/`. Their XML doc comments are detailed and authoritative.

### 4a. Library backend: `IConnection<ILibraryProvider>`

Use this for "play music from service/folder/server X".

Register: `services.AddSingleton<IConnection<ILibraryProvider>, MyConnection>();`
**Multiple connections can coexist.** The UI lists all of them on the setup screen.

Flow (driven by the desktop UI's `ConnectionController`):

1. The user picks your connection, which is identified by `IConnection.ID`. **Keep the ID stable**, because it's persisted to settings.
2. The UI shows the methods from `GetConnectionAuthenticationMethods()`. Each method is a list of `AuthenticationField(Id, Kind, Label, Required)`, and `Kind` is one of `Email | Text | Password | Number`. Return a method with zero fields if no auth is needed (see Fake).
3. The user types a URL, and `CheckURLAsync(url)` must return `true` if it points to something you support. **Return `false` and don't throw** on bad input. It runs with a 10 s timeout. The "URL" can be any string you like. Fake uses `fake://local?songs=1000`, and a local-files plugin could accept a filesystem path.
4. `GetAuthTokenAsync(url, authMethodId, fieldValues)` returns a **string token**. Throw `InvalidCredentialsException`, `InvalidAuthMethodException`, `MissingAuthFieldException` or `UnsuccessfulHTTPResponseException` as appropriate.
5. `ConnectAsync(url, token)` returns your `ILibraryProvider`. The connection ID, URL and token are saved to `settings.json` **in plain text**, and on next launch `ConnectAsync` is called directly with the saved values. So the token must be **self-sufficient for recreating the provider** and must not be a raw password if you can avoid it.

The provider is then assigned to `ILibrary.Provider`. Only one provider is active at a time.

The same flow works for anything else that needs a login, not just libraries. Connections are grouped into **scopes**, one per type of service they produce. The `library` scope is `IConnection<ILibraryProvider>`. To add one, implement `IConnection<MyClient>` and register the scope:

```csharp
services
    .AddSingleton<IConnection<MyClient>, MyConnection>()
    .AddConnectionScope<MyClient>("my-scope");
```

Then inject `IConnectionManager<MyClient>` to read `Current` (`null` until logged in) or subscribe to `Connected` / `Disconnected`. Call `CheckStoredAuth()` to restore a saved login. Inside the desktop UI, `<ConnectionForm scope="my-scope" />` shows the same login form for any scope. See the Lidarr finder (scope `finder`) for an example.

`ILibraryProvider` responsibilities:

| Member | Notes |
|---|---|
| `GetAllAlbums / GetAllSongs / GetAllPlaylists / GetAllArtists` | `IAsyncEnumerable`. Called in parallel on every library reload and cached by the core `Library`. Stream results page by page (`yield return`) and honor the `CancellationToken` (use `[EnumeratorCancellation]`). |
| `GetContainerSongs(containerID)` | `containerID` is **either an album ID or a playlist ID**, so IDs must be unique across item kinds within your provider. Return songs in play order. Return empty for unknown IDs. |
| `GetPlaylistItems(playlistID)` | Like the above, but each item carries an `ItemID` that is stable across reorders and duplicates. If your backend has no such concept, synthesize one. |
| `DeletePlaylists(ids)` | Delete on the backend. |
| `GetAudioStream(songID, supportedFormats)` | **See the audio format rules below.** |
| `GetHomeScreenSections()` / `GetHomeScreenSectionItems(id, limit)` | Rows on the home screen ("Recently added" and so on). Items are `LibraryItem`, a union of `Album`, `Song` and `Playlist`; convert with a cast: `(LibraryItem)album`. Returning an empty list of sections is fine. |

Models (`src/Dollop.API/Models.cs`, all immutable records):

```csharp
record ImageSet(string? Full, string? Thumbnail);          // URLs (http(s) or data:). Thumbnail ≈ 64×64. null = no image.
record ShortArtist(string Id, string Name);
record Album(string Id, Guid MBReleaseGroupID, string Title, ShortArtist[] Artists, int Year, float TotalSeconds, int SongCount, ImageSet PrimaryImage);
record Song(string Id, Guid MBTrackID, string Title, ShortArtist[] Artists, string AlbumID, float Duration /*seconds*/, ImageSet PrimaryImage);
record Playlist(string Id, string Title, float TotalSeconds, int SongCount, string? Overview, ImageSet PrimaryImage);
record Artist(string Id, Guid MBArtistID, string Name, ImageSet PrimaryImage);
record PlaylistItem(Song Song, string ItemID);
```

- Use `Guid.Empty` for unknown MusicBrainz IDs.
- `Song.AlbumID` should reference an album your provider also returns.
- Image URLs are loaded **directly by the UI's webview**, which can't add auth headers. Either use URLs that are publicly reachable or carry their auth in the query string (as Jellyfin does), or use `data:` URLs (as Fake does).

**Audio format rules (important):**

- `GetAudioStream` returns `AudioStream(Stream DataStream, AudioFormat Format)`, where `AudioFormat(AudioContainer Container, AudioCodec Codec, int MaxSampleRate)` is a **record compared by value**.
- `supportedFormats` is the list of formats the current audio pipeline can play, **in order of preference**, or `null` meaning "anything". If your backend can transcode, honor the first one you can produce.
- **Report the true format** of the bytes you return. The core caches the file to disk under that format and chooses a decoder by **exact match** on it.
- With the stock plugins (Miniaudio player + built-in decoder), the **only playable format is `new AudioFormat(AudioContainer.OGG, AudioCodec.Vorbis, 48000)`**. If your source is MP3/FLAC/etc. and can't be transcoded server-side, the user also needs a decoder plugin (section 4c). Tell the user this.
- The stream you return doesn't need to be seekable. The core wraps it in a disk-cached stream and takes ownership, so don't dispose it yourself.

Minimal skeleton (modeled on `Dollop.Plugins.Library.Fake`):

```csharp
using Dollop.API;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Library.Example;

public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.Library.Example";

    void IPlugin.OnRegister(IServiceCollection services)
    {
        services.AddSingleton<IConnection<ILibraryProvider>, ExampleConnection>();
    }
}

class ExampleConnection(ILogger<ExampleConnection> Logger, ILoggerFactory LoggerFactory) : IConnection<ILibraryProvider>
{
    public string ID => "example";
    public string Name => "Example server";
    public string Icon => "data:image/svg+xml;base64,...";   // ≥ 32×32

    public IReadOnlyCollection<ConnectionAuthenticationMethod> GetConnectionAuthenticationMethods() =>
    [
        new("password", "Username and password",
        [
            new("username", AuthenticationFieldKind.Text, "Username", true),
            new("password", AuthenticationFieldKind.Password, "Password", true),
        ]),
    ];

    public async Task<bool> CheckURLAsync(string url, CancellationToken cancellationToken = default)
    {
        try { /* ping the server */ return true; }
        catch (Exception e) { Logger.LogDebug(e, "Bad URL {URL}", url); return false; }
    }

    public async Task<string> GetAuthTokenAsync(string url, string authMethodId, IReadOnlyDictionary<string, string?> fieldValues, CancellationToken cancellationToken = default)
    {
        if (authMethodId != "password") throw new InvalidAuthMethodException(authMethodId);
        if (!fieldValues.TryGetValue("username", out var user) || user is null) throw new MissingAuthFieldException("username");
        // ... log in, throw InvalidCredentialsException on 401 ...
        return "token";
    }

    public Task<ILibraryProvider> ConnectAsync(string url, string authToken, CancellationToken cancellationToken = default) =>
        Task.FromResult<ILibraryProvider>(new ExampleLibraryProvider(url, authToken, LoggerFactory.CreateLogger<ExampleLibraryProvider>()));
}
```

### 4b. Audio output: `IAudioPlayer`

Use this for a different sound backend (a different audio library, network sink, etc.).

Register: `services.AddSingleton<IAudioPlayer, MyPlayer>();`
**Only one `IAudioPlayer` is used**, and with DI the last registration wins, so a second player plugin conflicts with Miniaudio. Tell the user to remove the Miniaudio plugin folder if they install yours.

The class must implement `IAudioPlayer` **plus at least one** of:

- `IStreamAudioPlayer`: receives the **encoded** stream (`Load(Stream)`) and decodes it itself. Declare `SupportedFormats` (in preference order, or `null` for "anything"), and the library provider will be asked for those formats.
- `ISampleAudioPlayer`: receives an `ISampleReader` that produces **interleaved f32 PCM** (`ReadSamples(Span<float>)`, `Channels`, `SampleRate`, `SeekTo`). Dollop picks a decoder from the registered `IAudioDecoder`s.

If you implement both, the stream path is preferred.

`IAudioPlayer` contract:

- `IObservable<PlaybackStatus> Status` must be **hot** (use a `BehaviorSubject`). Its values are `Empty`, `Preloading`, `Playing`, `Paused` and `Seeking`. **A `Playing` → `Empty` transition is how the core knows a song finished and advances to the next one**, so emit `Empty` when the track ends naturally.
- `IObservable<TimeSpan> Position` must be hot, ideally throttled to about 5 Hz.
- `event Action<Exception> ReadErrored` is raised on decode/read failures.
- `Volume` is linear, from 0.0 to 1.0.
- `Stop()`, `SetPaused(bool)` and `Seek(TimeSpan)`.
- `Load(...)` replaces the current track. **The player takes ownership** of the stream/reader and must dispose it.
- Calls can come from different threads, so lock your state. Raise events off the audio thread (Miniaudio uses `ThreadPool.QueueUserWorkItem`).

See `src/Dollop.Plugins.AudioPlayer.Miniaudio/MiniaudioPlayer.cs`.

### 4c. Decoder: `IAudioDecoder`

Use this to add support for MP3, FLAC, Opus and so on for `ISampleAudioPlayer`s.

Register: `services.AddSingleton<IAudioDecoder, MyDecoder>();`
**Many decoders can coexist.** The core resolves `IEnumerable<IAudioDecoder>`, gathers all their `SupportedFormats`, asks the library provider for one of them, then tries each decoder whose `SupportedFormats` contains the returned format (exact record match).

```csharp
IReadOnlyCollection<AudioFormat> SupportedFormats { get; }
bool TryDecode(Stream stream, out ISampleReader reader);
```

- If you return `true`, the reader owns the stream and must dispose it in `Dispose()`.
- If you return `false`, **leave the stream open**, because another decoder may try it.
- The stream is seekable, but **`Length` throws `NotSupportedException`** (it may still be downloading). Reads can block while data arrives, so honor `ISampleReader.ReadTimeout` by forwarding it to `stream.ReadTimeout`.
- Prefer returning `false` over throwing for "not my format". Exceptions are caught and logged, though.
- Reference: `src/Dollop/Audio/VorbisDecoderFactory.cs`.

### 4d. Integrations: observe and control playback

Use this for Discord rich presence, scrobbling (Last.fm/ListenBrainz), media keys, remote control over HTTP, notifications, lyrics, sleep timers and the like.

Register an `IHostedService` and inject the core services:

| Service | Use it for |
|---|---|
| `IPlayer` | `State` (`IObservable<PlayerState>` with `Song`, `ContextID`, `IsPaused`, `Volume` and `LoopMode`), `Position` (`IObservable<TimeSpan>`), the `Seeked` event; control via `PlaySong(contextID, index)`, `SetPaused`, `SetVolume`, `SetLoopMode`, `Seek`, `SkipForwards` and `SkipBackwards`. |
| `ISongQueue` | The up-next queue: `State`, `Enqueue`, `MoveQueued`, `RemoveQueued`, `ClearQueued`, `Context`. |
| `ILibrary` | Cached library: `AllSongs`/`AllAlbums`/…, `LookupSong(id)` and so on, `GetContainerSongs`, `WaitForLoad()`. `Library.Provider` may be **`null`** (not logged in yet) and may change at any time, so check it on every use. |
| `IMediaCacheManager` | Find cached audio files on disk. |
| `IEnumerable<IConnection<ILibraryProvider>>` | All installed library backends. |
| `IConnectionManager<TService>` | Login state of a connection scope, e.g. `IConnectionManager<ILibraryProvider>`. |

`IPlayer` and `ILibrary` are **not meant to be implemented by plugins**, only consumed.

These observables come from System.Reactive (`using System.Reactive.Linq;`), so use `Throttle`, `DistinctUntilChanged`, `Select(s => s.Song?.Id)` etc. Keep the `IDisposable` from `Subscribe` and dispose it in `StopAsync`. `src/Dollop.Plugins.Library.Jellyfin/JellyfinInterface.cs` is a good example of reporting playback to an external service.

```csharp
class ScrobblerService(IPlayer Player, ILogger<ScrobblerService> Logger) : IHostedService
{
    private IDisposable? Subscription;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        Subscription = Player.State
            .Select(s => s.Song)
            .DistinctUntilChanged(s => s?.Id)
            .Where(s => s != null)
            .Subscribe(song => Logger.LogInformation("Now playing {Title}", song!.Title));
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Subscription?.Dispose();
        return Task.CompletedTask;
    }
}
```

### 4e. CLI commands

Override `AddCommands(RootCommand command)` and add `System.CommandLine` `Command`s. If the command needs services, store the `IHost` from `OnBuilt` and resolve from `host.Services` inside the command action (see `src/Dollop.Plugins.Interface.Desktop/Plugin.cs`, the `generate-ts` command).

### 4f. A whole new UI

This is possible (the desktop UI is itself a plugin). Write an `IHostedService` that drives `IPlayer`, `ILibrary`, `ISongQueue` and `IConnection`s directly. Note that the desktop plugin's RPC layer (`IController`, `Router`) lives **inside the desktop plugin**, not in `Dollop.API`. Other plugins **cannot** add controllers or pages to the existing desktop UI, because those types aren't shared across plugin load contexts. If the user wants to add something to the existing UI, that's a change to `Dollop.Plugins.Interface.Desktop` itself, not a separate plugin.

## 5. Settings, logging, files

**Settings.** Inject `ISettingsSection<T>`, where `T` is a record with a parameterless constructor:

```csharp
public record ExampleSettings(bool Enabled, string? ApiKey)
{
    public ExampleSettings() : this(true, null) { }   // defaults
}

class MyService(ISettingsSection<ExampleSettings> Settings)
{
    void Foo() => Settings.Update(s => s with { Enabled = false });   // writes settings.json immediately
    bool IsOn => Settings.Current.Enabled;
}
```

- The section is stored in the shared `settings.json` under the key **`typeof(T).Name`** (the short type name, without the namespace). **Give your settings type a distinctive name** (e.g. `LastFmScrobblerSettings`, not `Settings` or `Options`) or you'll overwrite another plugin's section.
- There is currently no settings UI for plugins. Users edit `settings.json` by hand (`~/.config/dollop/settings.json` on Linux, `%APPDATA%\dollop\settings.json` on Windows).
- `ISettingsFile` gives raw `JsonObject` access when you need it.

**Logging.** Inject `ILogger<T>` (Microsoft.Extensions.Logging, backed by Serilog). Use structured templates (`Logger.LogInformation("Loaded {Count} songs", n)`), not string interpolation. Logs go to the console and a rolling file. `--log-level Debug` shows debug logs on the console.

**Your own files.** Dollop's path helper is internal to the host. Use `Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)` (or `ApplicationData`) plus `dollop/<your-plugin-id>/`.

**Embedded assets.** Use `<EmbeddedResource Include="x.ogg" LogicalName="x.ogg" />` and `typeof(Plugin).Assembly.GetManifestResourceStream("x.ogg")` (see Fake).

## 6. Gotchas checklist

Go through this before saying the plugin is done:

- [ ] Exactly **one** `public class … : IPlugin` with a parameterless constructor. Everything else can be `internal`.
- [ ] The DLL name contains `Plugin`, and it's published into its **own folder** under `plugins/`.
- [ ] `Dollop.API`, `System.Reactive`, `System.CommandLine` and `Microsoft.Extensions.*` are referenced with `ExcludeAssets="runtime"` (automatic with `Plugin.props`).
- [ ] It builds with **zero warnings** (`TreatWarningsAsErrors`).
- [ ] All async methods accept and pass along the `CancellationToken`.
- [ ] Nothing blocks in `OnRegister`, constructors or `StartAsync`. Kick off background work and return.
- [ ] Code that touches `ILibrary.Provider` handles `null` and the provider changing at any time.
- [ ] Library plugin: IDs are unique across albums and playlists, the `AudioFormat` you return is exactly what you send, and you've considered whether the stock pipeline can play it (OGG/Vorbis/48000).
- [ ] Audio player/decoder: ownership of streams/readers is respected, `Status` goes `Playing` → `Empty` at end of track, and events don't fire on the realtime audio thread.
- [ ] Settings record name is unique and has a parameterless constructor with sensible defaults.
- [ ] Secrets: a token you return from `GetAuthTokenAsync` is stored in plain text, so prefer revocable tokens over passwords.

## 7. Building and testing

```sh
dotnet build Dollop.slnx                 # builds everything, publishes plugins into src/Dollop/bin/Debug/net11.0/plugins/
dotnet run --project src/Dollop -- --log-level Debug
```

- On startup look for `Loading plugin <name>` and `Loaded N plugins` in the log. `No plugin types found in …` almost always means `Dollop.API.dll` was copied into your plugin folder (see 3b).
- For library plugins, the Fake library (`fake://local?songs=200000&latency=50`, Debug builds only) is useful for comparing behavior.
- Unit tests go in `src/Dollop.Tests` if the user wants them.

## 8. When you're unsure

Read the source. The most useful files, in order:

1. `src/Dollop.API/*.cs`: every public contract, with doc comments
2. `src/Dollop.Plugins.Library.Fake/`: a complete, small library plugin
3. `src/Dollop.Plugins.Interface.Linux/`: a complete integration plugin
4. `src/Dollop/Program.cs` and `src/Dollop/Plugins/PluginRegistry.cs`: startup and loading
5. `src/Dollop/Audio/Player.cs` (`TryLoadSong`) and `docs/audio-loading.mmd`: how audio formats, decoders and players are chosen
