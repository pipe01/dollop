namespace Dollop.API;

public interface IPlayer
{
    bool IsPaused { get; set; }
    float Volume { get; set; }
    TimeSpan Position { get; set; }

    void Play(Stream stream);
}
