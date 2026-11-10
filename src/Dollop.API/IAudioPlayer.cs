namespace Dollop.API;

public interface IAudioPlayer
{
    AudioFormat[]? SupportedFormats { get; }

    IObservable<PlaybackStatus> Status { get; }

    float Volume { get; set; }
    IObservable<TimeSpan> Position { get; }

    void Load(Stream stream, bool startPlaying);
    void Stop();

    void SetPaused(bool paused);
    void Seek(TimeSpan time);
}
