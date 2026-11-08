using Dollop.API;
using Dollop.Desktop.RPC;
using Dollop.Library;
using Microsoft.Extensions.Logging;

namespace Dollop.Audio;

public class PlayerController(IAudioPlayer AudioPlayer, CurrentLibraryProvider Library, ILogger<PlayerController> Logger) : IController
{
    // public event Action<Song?>? SongChanged;
    // public event Action<PlaybackStatus>? StatusChanged;
    // public event Action<float>? TimeChanged;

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
