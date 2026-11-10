namespace Dollop.API;

public record PlayerState(Song? Song, PlaybackStatus PlaybackStatus, float Position, float Volume);

public interface IPlayer
{
    event Action<PlayerState>? StatusChanged;
    PlayerState State { get; }

    Task PlaySong(string contextID, int songIndex, CancellationToken cancellationToken = default);
    void SetPaused(bool paused);
    void Seek(TimeSpan time);
}
