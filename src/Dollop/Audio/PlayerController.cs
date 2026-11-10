using Dollop.API;
using Dollop.Desktop.RPC;

namespace Dollop.Audio;

public class PlayerController(IPlayer Player) : IController
{
    public PlayerState State => Player.State;

    public event Action<PlayerState> StatusChanged
    {
        add => Player.StatusChanged += value;
        remove => Player.StatusChanged -= value;
    }

    public Task PlaySong(string contextID, int songIndex, CancellationToken cancellationToken)
        => Player.PlaySong(contextID, songIndex, cancellationToken);

    public void SetPaused(bool paused) => Player.SetPaused(paused);

    public void Seek(float time) => Player.Seek(TimeSpan.FromSeconds(time));
}
