using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Dollop.API;

namespace Dollop;

class ResourceManager : IResourceManager
{
    private readonly Dictionary<Guid, (string, Func<Stream>)> RegisteredFiles = [];

    public Guid Register(string mimeType, Func<Stream> getter)
    {
        var id = Guid.NewGuid();
        RegisteredFiles.Add(id, (mimeType, getter));
        return id;
    }

    public Guid Register(string mimeType, string embeddedResourceName)
    {
        var assembly = Assembly.GetCallingAssembly();
        if (Array.IndexOf(assembly.GetManifestResourceNames(), embeddedResourceName) == -1)
            throw new ArgumentException($"Embedded resource {embeddedResourceName} not found in assembly {assembly.FullName}", nameof(embeddedResourceName));

        return Register(mimeType, () => assembly.GetManifestResourceStream(embeddedResourceName)!);
    }

    public bool TryRead(Guid id, [MaybeNullWhen(false)] out string mimeType, [MaybeNullWhen(false)] out Stream stream)
    {
        if (RegisteredFiles.TryGetValue(id, out var item))
        {
            mimeType = item.Item1;
            stream = item.Item2();
            return true;
        }

        mimeType = null;
        stream = null;
        return false;
    }

    public void Unregister(Guid id) => RegisteredFiles.Remove(id);
}
