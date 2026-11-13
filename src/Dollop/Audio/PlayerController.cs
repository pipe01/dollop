using Dollop.API;
using Dollop.Desktop.RPC;

namespace Dollop.Audio;

public class PlayerController(IPlayer Player) : IController
{
    public PlayerState State => Player.State;
    public float Position => Player.Position;

    public event Action<PlayerState> StatusChanged
    {
        add => Player.StateChanged += value;
        remove => Player.StateChanged -= value;
    }
    public event Action<float> PositionChanged
    {
        add => Player.PositionChanged += value;
        remove => Player.PositionChanged -= value;
    }

    public Task PlaySong(string contextID, int songIndex, CancellationToken cancellationToken)
        => Player.PlaySong(contextID, songIndex, cancellationToken);

    public void SetPaused(bool paused) => Player.SetPaused(paused);
    public void SetVolume(float volume) => Player.SetVolume(volume);

    public void Seek(float time) => Player.Seek(TimeSpan.FromSeconds(time));
}
