using System.Diagnostics.CodeAnalysis;

namespace Dollop.API;

public interface IAudioDecoder
{
    IReadOnlyCollection<AudioFormat> SupportedFormats { get; }

    // the reader must eventually close the stream if this method returns true, but not otherwise
    bool TryDecode(Stream stream, [MaybeNullWhen(false)] out ISampleReader reader);
}
