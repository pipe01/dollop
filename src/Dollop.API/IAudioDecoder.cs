using System.Diagnostics.CodeAnalysis;

namespace Dollop.API;

/// <summary>
/// Represents a decoder that can turn encoded audio streams into samples.
/// </summary>
public interface IAudioDecoder
{
    /// <summary>
    /// The audio formats that this decoder is able to decode.
    /// </summary>
    IReadOnlyCollection<AudioFormat> SupportedFormats { get; }

    /// <summary>
    /// Tries to create a sample reader that decodes the given audio stream.
    /// </summary>
    /// <remarks>
    /// If this method returns <c>true</c>, the reader takes ownership of <paramref name="stream"/> and must eventually close it.
    /// Otherwise, the stream must be left open, since it may be passed to another decoder.
    /// </remarks>
    /// <param name="stream">The encoded audio stream to decode.</param>
    /// <param name="reader">The reader for the decoded samples, or <c>null</c> if the stream could not be decoded.</param>
    /// <returns><c>true</c> if the stream could be decoded, <c>false</c> otherwise.</returns>
    bool TryDecode(Stream stream, [MaybeNullWhen(false)] out ISampleReader reader);
}
