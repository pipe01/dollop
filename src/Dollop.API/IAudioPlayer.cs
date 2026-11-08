namespace Dollop.API;

public interface IAudioPlayer
{
    AudioFormat[]? SupportedFormats { get; }

    IObservable<PlaybackStatus> Status { get; }

    float Volume { get; set; }
    IObservable<TimeSpan> Position { get; }

    void Play(Stream stream);
    void Stop();

    void SetPaused(bool paused);
}
