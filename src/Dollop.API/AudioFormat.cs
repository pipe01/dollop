namespace Dollop.API;

public enum AudioContainer
{
    MP3,
    FLAC,
    OGG,
    WAV,
}

public enum AudioCodec
{
    MP3,
    FLAC,
    OGG,
    PCM,
    Vorbis,
}

public record AudioFormat(AudioContainer Container, AudioCodec Codec, int MaxSampleRate);
