#if RELEASE

using System.Net.Mime;
using System.Reflection;

namespace Dollop.Plugins.Interface.Desktop;

static class Resources
{
    private const string FolderPrefix = "Frontend.dist";

    private static readonly Assembly Assembly = Assembly.GetExecutingAssembly();
    private static readonly string Prefix = $"{Assembly.GetName().Name}.{FolderPrefix}";
    private static readonly HashSet<string> ResourceNames = [];

    static Resources()
    {
        ResourceNames = [.. Assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(Prefix))
            .Select(n => n[Prefix.Length..])];
    }

    public static Stream? GetStream(string urlPath, out string? contentType)
    {
        var name = urlPath.Replace('/', '.');

        if (!ResourceNames.Contains(name))
        {
            contentType = null;
            return null;
        }

        var stream = Assembly.GetManifestResourceStream(Prefix + name);
        contentType = MediaTypeMap.GetMediaType(urlPath);
        return stream;
    }
}

#endif
