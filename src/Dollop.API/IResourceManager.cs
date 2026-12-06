using System.Diagnostics.CodeAnalysis;

namespace Dollop.API;

/// <summary>
/// Keeps a registry of resources, such as images, that plugins expose to the rest of the application.
/// Each registered resource is identified by a <see cref="Guid"/>, which can be handed out
/// (for example via <see cref="IConnection.Icon"/>) and later resolved back into its contents.
/// </summary>
/// <remarks>
/// Registrations live in memory and are not persisted, so resource IDs are only valid for the current run
/// and must not be stored. Each call to a <c>Register</c> overload creates a new ID, so register a given
/// resource only once and reuse the returned ID.
/// </remarks>
public interface IResourceManager
{
    /// <summary>
    /// Registers a resource whose contents are produced on demand by <paramref name="getter"/>.
    /// </summary>
    /// <param name="mimeType">The MIME type of the resource, such as <c>image/png</c>.</param>
    /// <param name="getter">
    /// A function that returns a new stream with the resource's contents. It is called every time the resource is read,
    /// and the caller of <see cref="TryRead"/> takes ownership of (and disposes) the returned stream.
    /// </param>
    /// <returns>The ID that identifies the newly registered resource.</returns>
    Guid Register(string mimeType, Func<Stream> getter);

    /// <summary>
    /// Registers a resource that is embedded in the calling assembly.
    /// </summary>
    /// <param name="mimeType">The MIME type of the resource, such as <c>image/svg+xml</c>.</param>
    /// <param name="embeddedResourceName">
    /// The manifest name of the embedded resource in the calling assembly. You may set a <c>LogicalName</c> on the
    /// <c>EmbeddedResource</c> item in the project file to give it a predictable name, such as <c>icon.svg</c>.
    /// </param>
    /// <returns>The ID that identifies the newly registered resource.</returns>
    /// <exception cref="ArgumentException">
    /// The calling assembly has no embedded resource named <paramref name="embeddedResourceName"/>.
    /// </exception>
    Guid Register(string mimeType, string embeddedResourceName);

    /// <summary>
    /// Removes a previously registered resource. Does nothing if <paramref name="id"/> is not registered.
    /// </summary>
    /// <param name="id">The ID returned when the resource was registered.</param>
    void Unregister(Guid id);

    /// <summary>
    /// Opens a registered resource for reading.
    /// </summary>
    /// <param name="id">The ID returned when the resource was registered.</param>
    /// <param name="mimeType">When this method returns <see langword="true"/>, the MIME type of the resource.</param>
    /// <param name="stream">
    /// When this method returns <see langword="true"/>, a new stream with the resource's contents.
    /// The caller is responsible for disposing it.
    /// </param>
    /// <returns><see langword="true"/> if a resource with the given ID is registered; otherwise <see langword="false"/>.</returns>
    bool TryRead(Guid id, [MaybeNullWhen(false)] out string mimeType, [MaybeNullWhen(false)] out Stream stream);
}
