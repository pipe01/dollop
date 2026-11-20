namespace Dollop.API;

/// <summary>
/// Represents an audio container, which is the format of the audio file.
/// </summary>
public enum AudioContainer
{
    /// <summary>
    /// The audio file is in MP3 format.
    /// </summary>
    MP3,
    /// <summary>
    /// The audio file is in FLAC format.
    /// </summary>
    FLAC,
    /// <summary>
    /// The audio file is in OGG format.
    /// </summary>
    OGG,
    /// <summary>
    /// The audio file is in WAV format.
    /// </summary>
    WAV,
}

/// <summary>
/// Represents an audio codec, which is the algorithm used to encode and decode the audio file inside its container.
/// </summary>
public enum AudioCodec
{
    /// <summary>
    /// The audio file is encoded with the MP3 codec.
    /// </summary>
    MP3,
    /// <summary>
    /// The audio file is encoded with the FLAC codec.
    /// </summary>
    FLAC,
    /// <summary>
    /// The audio file is encoded with the OGG codec.
    /// </summary>
    OGG,
    /// <summary>
    /// The audio file is encoded with the PCM codec.
    /// </summary>
    PCM,
    /// <summary>
    /// The audio file is encoded with the Vorbis codec.
    /// </summary>
    Vorbis,
}

/// <summary>
/// Represents an audio format, which consists of a container, codec, and maximum sample rate.
/// </summary>
/// <param name="Container">The container of the audio file.</param>
/// <param name="Codec">The codec of the audio file.</param>
/// <param name="MaxSampleRate">The maximum sample rate of the audio file.</param>
public record AudioFormat(AudioContainer Container, AudioCodec Codec, int MaxSampleRate);
