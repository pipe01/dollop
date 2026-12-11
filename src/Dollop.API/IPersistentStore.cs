using System.Diagnostics.CodeAnalysis;

namespace Dollop.API;

public interface IPersistentStore
{
    void Write<T>(Guid key, T value);

    bool TryRead<T>(Guid key, [MaybeNullWhen(false)] out T value);
}
