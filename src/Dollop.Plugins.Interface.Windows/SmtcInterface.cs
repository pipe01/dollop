using System.Reactive.Linq;
using Dollop.API;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Windows.Media;
using Windows.Media.Playback;
using Windows.Storage.Streams;

namespace Dollop.Plugins.Interface.Windows;

public class SmtcInterface : IHostedService
{
    private readonly IPlayer Player;
    private readonly ILibrary Library;
    private readonly ILogger Logger;

    private readonly MediaPlayer MediaPlayer;
    private SystemMediaTransportControls Smtc => MediaPlayer.SystemMediaTransportControls;

    private IDisposable? Subscription;

    public SmtcInterface(IPlayer player, ILibrary library, ILogger<SmtcInterface> logger)
    {
        Player = player;
        Library = library;
        Logger = logger;

        MediaPlayer = new MediaPlayer();
        MediaPlayer.CommandManager.IsEnabled = false;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        Smtc.IsEnabled = true;
        Smtc.ButtonPressed += OnButtonPressed;

        var display = Smtc.DisplayUpdater;

        Subscription = Player.State
            .DistinctUntilChanged(s => (s.Song, s.IsPaused))
            .Select(s =>
            {
                if (s.Song != null)
                    return Observable.FromAsync(ct => Library.GetAlbum(s.Song.AlbumID, ct)).Select(a => (s, a));
                else
                    return Observable.Return<(PlayerState, Album?)>((s, null));
            })
            .Switch()
            .Subscribe(pair =>
            {
                var (state, album) = pair;

                Logger.LogDebug("Updating SMTC display");

                try
                {
                    if (state.Song is { } song)
                    {
                        Smtc.IsNextEnabled = true;
                        Smtc.IsPreviousEnabled = true;
                        Smtc.IsPauseEnabled = true;
                        Smtc.IsPlayEnabled = true;

                        display.ClearAll();

                        if ((song.PrimaryImage.Full ?? song.PrimaryImage.Thumbnail) is { } imageUrl && Uri.TryCreate(imageUrl, UriKind.Absolute, out var imageUri))
                            display.Thumbnail = RandomAccessStreamReference.CreateFromUri(imageUri);

                        display.Type = MediaPlaybackType.Music;
                        display.MusicProperties.Title = song.Title;
                        display.MusicProperties.Artist = string.Join(", ", song.Artists.Select(a => a.Name));
                        display.MusicProperties.TrackNumber = (uint)song.IndexInAlbum + 1;
                        if (album != null)
                        {
                            display.MusicProperties.AlbumTitle = album.Title;
                            display.MusicProperties.AlbumArtist = string.Join(", ", album.Artists.Select(a => a.Name));
                            display.MusicProperties.AlbumTrackCount = (uint)album.SongCount;
                        }
                        display.Update();

                        Smtc.PlaybackStatus = state.IsPaused ? MediaPlaybackStatus.Paused : MediaPlaybackStatus.Playing;
                    }
                    else
                    {
                        Smtc.IsNextEnabled = false;
                        Smtc.IsPreviousEnabled = false;
                        Smtc.IsPauseEnabled = false;
                        Smtc.IsPlayEnabled = false;

                        Smtc.PlaybackStatus = MediaPlaybackStatus.Stopped;
                    }

                    Logger.LogDebug("Done updating SMTC display");
                }
                catch (Exception e)
                {
                    Logger.LogWarning(e, "Failed to update SMTC display");
                }
            });

        return Task.CompletedTask;
    }

    private void OnButtonPressed(SystemMediaTransportControls smtc, SystemMediaTransportControlsButtonPressedEventArgs args)
    {
        Logger.LogDebug("Pressed button {Button}", args.Button);

        switch (args.Button)
        {
            case SystemMediaTransportControlsButton.Play:
                Player.SetPaused(false);
                break;
            case SystemMediaTransportControlsButton.Pause:
                Player.SetPaused(true);
                break;
            case SystemMediaTransportControlsButton.Previous:
                Player.SkipBackwards();
                break;
            case SystemMediaTransportControlsButton.Next:
                Player.SkipForwards();
                break;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Subscription?.Dispose();

        Smtc.ButtonPressed -= OnButtonPressed;
        Smtc.IsEnabled = false;
        MediaPlayer.Dispose();

        return Task.CompletedTask;
    }
}
