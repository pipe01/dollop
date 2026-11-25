using Tmds.DBus.Protocol;
using Mpris.DBus;
using System.Runtime.InteropServices;
using Dollop.API;
using System.Text.RegularExpressions;
using System.Reactive.Linq;

namespace Dollop.Plugins.Interface.MPRIS;

partial class MprisHandler : DBusHandler, IPlayerHandler, IPlayerProperties, IMediaPlayer2Handler, IMediaPlayer2Properties
{
    private readonly IPlayer Player;

    public MprisHandler(DBusConnection connection, IPlayer player, ILibrary library) : base(connection, "/org/mpris/MediaPlayer2", false)
    {
        Player = player;

        player.State
            .Select(s =>
            {
                if (s.Song != null)
                    return Observable.FromAsync(ct => library.LookupAlbum(s.Song.AlbumID, ct));
                else
                    return Observable.Return<Album?>(null);
            })
            .Switch()
            .Zip(player.State)
            .Subscribe(p => OnStateUpdated(p.Second, p.First));

        player.Position.Subscribe(pos => OnPositionUpdated(pos, false));
        player.Seeked += pos => OnPositionUpdated(pos, true);
    }

    private PlayerState State = PlayerState.Empty;

    string IPlayerProperties.PlaybackStatus => State.PlaybackStatus switch
    {
        PlaybackStatus.Empty or PlaybackStatus.Preloading => "Stopped",
        PlaybackStatus.Playing or PlaybackStatus.Seeking => "Playing",
        PlaybackStatus.Paused => "Paused",
        _ => "Stopped"
    };

    public string LoopStatus
    {
        get => State.LoopMode switch
        {
            LoopMode.None => "None",
            LoopMode.Song => "Track",
            LoopMode.All => "Playlist",
            _ => "None"
        };
        set => Player.SetLoopMode(value switch
        {
            "None" => LoopMode.None,
            "Track" => LoopMode.Song,
            "Playlist" => LoopMode.All,
            _ => throw new ArgumentException($"Invalid loop status: {value}")
        });
    }
    double IPlayerProperties.Rate { get => 1; set => throw new NotImplementedException(); }
    bool IPlayerProperties.Shuffle { get => false; set => throw new NotImplementedException(); }

    public Dictionary<string, VariantValue> Metadata { get; private set; } = [];

    public double Volume
    {
        get => State.Volume;
        set => Player.SetVolume((float)value);
    }

    public long Position { get; private set; }

    double IPlayerProperties.MinimumRate => 1;

    double IPlayerProperties.MaximumRate => 1;

    bool IPlayerProperties.CanGoNext => true;

    bool IPlayerProperties.CanGoPrevious => true;

    bool IPlayerProperties.CanPlay => true;

    bool IPlayerProperties.CanPause => true;

    bool IPlayerProperties.CanSeek => true;

    bool IPlayerProperties.CanControl => true;

    bool IMediaPlayer2Properties.CanQuit => true;

    bool IMediaPlayer2Properties.Fullscreen { get => false; set => throw new NotImplementedException(); }

    bool IMediaPlayer2Properties.CanSetFullscreen => false;

    bool IMediaPlayer2Properties.CanRaise => false;

    bool IMediaPlayer2Properties.HasTrackList => false;

    string IMediaPlayer2Properties.Identity => "Dollop";

    string IMediaPlayer2Properties.DesktopEntry => "";

    string[] IMediaPlayer2Properties.SupportedUriSchemes => [];

    string[] IMediaPlayer2Properties.SupportedMimeTypes => [];

    ValueTask<(string MimeType, SafeHandle Image)> IPlayerHandler.GetArtworkFdAsync()
    {
        throw new NotImplementedException();
    }

    ValueTask IPlayerHandler.HandleGetAllPropertiesAsync(IPlayerHandler.GetAllPropertiesContext context) => context.Handle(this);

    ValueTask IMediaPlayer2Handler.HandleGetAllPropertiesAsync(IMediaPlayer2Handler.GetAllPropertiesContext context) => context.Handle(this);

    ValueTask IPlayerHandler.HandleGetPropertyAsync(IPlayerHandler.GetPropertyContext context) => context.Handle(this);

    ValueTask IMediaPlayer2Handler.HandleGetPropertyAsync(IMediaPlayer2Handler.GetPropertyContext context) => context.Handle(this);

    ValueTask IPlayerHandler.HandleSetPropertyAsync(IPlayerHandler.SetPropertyContext context) => context.Handle(this);

    ValueTask IMediaPlayer2Handler.HandleSetPropertyAsync(IMediaPlayer2Handler.SetPropertyContext context) => context.Handle(this);

    async ValueTask IPlayerHandler.NextAsync()
    {
        await Player.SkipForwards();
    }

    ValueTask IPlayerHandler.OpenUriAsync(string uri)
    {
        throw new NotImplementedException();
    }

    ValueTask IPlayerHandler.PauseAsync()
    {
        Player.SetPaused(true);

        return ValueTask.CompletedTask;
    }

    ValueTask IPlayerHandler.PlayAsync()
    {
        Player.SetPaused(false);

        return ValueTask.CompletedTask;
    }

    ValueTask IPlayerHandler.PlayPauseAsync()
    {
        switch (State.PlaybackStatus)
        {
            case PlaybackStatus.Playing:
                Player.SetPaused(true);
                break;
            case PlaybackStatus.Paused:
                Player.SetPaused(false);
                break;
        }

        return ValueTask.CompletedTask;
    }

    async ValueTask IPlayerHandler.PreviousAsync()
    {
        await Player.SkipBackwards();
    }

    ValueTask IMediaPlayer2Handler.QuitAsync()
    {
        throw new NotImplementedException();
    }

    ValueTask IMediaPlayer2Handler.RaiseAsync()
    {
        throw new NotImplementedException();
    }

    async ValueTask IPlayerHandler.SeekAsync(long offset)
    {
        if (State.Song is not { } song)
            return;

        var target = TimeSpan.FromMicroseconds(Math.Max(0, Position + offset));

        if (target.TotalSeconds > song.Duration)
            await Player.SkipForwards();
        else
            Player.Seek(target);

        return;
    }

    ValueTask IPlayerHandler.SetPositionAsync(ObjectPath trackId, long position)
    {
        if (State.Song is { } song && trackId.ToString() == TrackPath(song))
            Player.Seek(TimeSpan.FromMicroseconds(position));

        return ValueTask.CompletedTask;
    }

    ValueTask IPlayerHandler.StopAsync()
    {
        throw new NotImplementedException();
    }

    [GeneratedRegex(@"[^A-Za-z0-9_]")]
    private static partial Regex ObjectPathCleaner { get; }

    private void OnStateUpdated(PlayerState state, Album? songAlbum)
    {
        State = state;

        Metadata = state.Song == null ? [] : new()
        {
            ["mpris:trackid"] = TrackPath(state.Song),
            ["mpris:length"] = (long)(state.Song.Duration * 1_000_000),
            ["xesam:title"] = state.Song.Title,
            ["xesam:album"] = songAlbum?.Title ?? "Unknown",
            ["xesam:artist"] = VariantValue.Array(state.Song.Artists.Select(a => a.Name).ToArray()),
            ["mpris:artUrl"] = state.Song.PrimaryImage.Full ?? "",
        };

        Connection.EmitPropertiesChanged(Path, this,
        [
            PlayerProperty.PlaybackStatus,
            PlayerProperty.LoopStatus,
            PlayerProperty.Volume,
            PlayerProperty.Metadata
        ]);
    }

    private void OnPositionUpdated(TimeSpan value, bool isSeek)
    {
        Position = (long)value.TotalMicroseconds;

        if (isSeek)
            Connection.EmitSeeked(Path, Position);
    }

    private static ObjectPath TrackPath(Song song) => "/track/" + ObjectPathCleaner.Replace(song.Id, "");
}
