using System.Reactive.Linq;
using Dollop.API;
using Dollop.Plugins.Interface.Desktop.RPC;

namespace Dollop.Plugins.Interface.Desktop.Controllers;

class PlayerController(IPlayer Player) : IController
{
    public IObservable<PlayerState> State => Player.State;
    public IObservable<float> Position => Player.Position.Select(t => (float)t.TotalSeconds);

    public Task PlaySong(string contextID, int songIndex, CancellationToken cancellationToken = default)
        => Player.PlaySong(contextID, songIndex, cancellationToken: cancellationToken);

    public void SetPaused(bool paused) => Player.SetPaused(paused);
    public void SetVolume(float volume) => Player.SetVolume(volume);
    public void SetLoopMode(LoopMode loopMode) => Player.SetLoopMode(loopMode);
    public void Seek(float time) => Player.Seek(TimeSpan.FromSeconds(time));
    public Task SkipBackwards(CancellationToken cancellationToken) => Player.SkipBackwards(cancellationToken);
    public Task SkipForwards(CancellationToken cancellationToken) => Player.SkipForwards(cancellationToken);
}
