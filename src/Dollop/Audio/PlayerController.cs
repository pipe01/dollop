using Dollop.API;
using Dollop.Desktop.RPC;
using Dollop.Library;

namespace Dollop.Audio;

public class PlayerController(IPlayer Player, CurrentLibraryProvider Library) : IController
{
    public async Task PlaySong(string id)
    {
        var stream = await Library.Current!.GetAudioStream(id);

        Player.Play(new BufferingStream(stream));
    }
}
