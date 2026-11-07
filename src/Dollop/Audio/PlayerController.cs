using Dollop.API;
using Dollop.Desktop.RPC;
using Dollop.Library;

namespace Dollop.Audio;

public class PlayerController(IPlayer Player, CurrentLibraryProvider Library) : IController
{
    public async Task PlaySong(string id)
    {
        var stream = await Library.Current!.GetAudioStream(id, Player.SupportedFormats);

        Player.Play(new BufferingStream(stream));
    }

    public void SetPaused(bool paused) => Player.IsPaused = paused;

    public void SetVolume(float volume) => Player.Volume = volume;
}
