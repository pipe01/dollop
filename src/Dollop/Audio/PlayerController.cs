using System.Reactive.Linq;
using Dollop.API;
using Dollop.Desktop.RPC;
using Dollop.Library;
using Microsoft.Extensions.Logging;

namespace Dollop.Audio;

public class PlayerController : IController
{
    private readonly IAudioPlayer AudioPlayer;
    private readonly CurrentLibraryProvider Library;
    private readonly ILogger<PlayerController> Logger;

    // public event Action<Song?>? SongChanged;
    public event Action<PlaybackStatus>? StatusChanged;
    public event Action<float>? TimeChanged;

    public PlayerController(IAudioPlayer audioPlayer, CurrentLibraryProvider library, ILogger<PlayerController> logger)
    {
        AudioPlayer = audioPlayer;
        Library = library;
        Logger = logger;

        // Only report position when the status changes, otherwise we can just extrapolate it
        audioPlayer.Position
            .Zip(audioPlayer.Status)
            .Distinct(p => p.Second)
            .Select(p => p.First)
            .Subscribe(t => TimeChanged?.Invoke((float)t.TotalSeconds));

        audioPlayer.Status
            .DistinctUntilChanged()
            .Subscribe(s => StatusChanged?.Invoke(s));

        audioPlayer.Status
            .Zip(audioPlayer.Status.Skip(1))
            .Where(v => v.First == PlaybackStatus.Playing && v.Second == PlaybackStatus.Ended)
            .Subscribe(_ => Console.WriteLine("Song ended"));
    }

    public async Task PlaySong(string id)
    {
        AudioPlayer.SetPaused(true);

        Logger.LogDebug("Fetching stream for song {}", id);

        var stream = await Library.Current!.GetAudioStream(id, AudioPlayer.SupportedFormats);

        Logger.LogDebug("Sending stream to player");

        AudioPlayer.Play(new BufferingStream(stream));
    }

    public void SetPaused(bool paused) => AudioPlayer.SetPaused(paused);

    public void SetVolume(float volume) => AudioPlayer.Volume = volume;
}
