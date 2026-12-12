using System.Diagnostics.CodeAnalysis;

namespace Dollop.API;

/// <summary>
/// Stores small pieces of state that should survive a restart, such as the last played song.
/// To get an instance of this interface you should inject one into your class, see the example.
/// </summary>
/// <remarks>
/// <para>
/// The store is kept in <see cref="IDollopPaths.CacheDir"/>, so it may be deleted at any time and is not meant for anything
/// the user chose. Use <see cref="ISettingsSection{T}"/> for preferences instead.
/// </para>
/// <para>
/// Values are held in memory and saved to disk a few seconds after the last write and when the app stops,
/// so the most recent changes may be lost if the app crashes. They are serialized with the default
/// <see cref="System.Text.Json.JsonSerializer"/> options.
/// </para>
/// <para>All members are safe to call from any thread.</para>
/// </remarks>
/// <example>
/// <code>
///     record LastSearch(string Query);
///
///     class MyClass(IPersistentStore Store)
///     {
///         // Generate a new GUID once and never change it
///         private static readonly Guid Key = Guid.Parse("00000000-0000-0000-0000-000000000000");
///
///         public string? GetLastQuery()
///             => Store.TryRead&lt;LastSearch&gt;(Key, out var last) ? last.Query : null;
///
///         public void Search(string query)
///         {
///             Store.Write(Key, new LastSearch(query));
///             // ...
///         }
///     }
/// </code>
/// </example>
public interface IPersistentStore
{
    /// <summary>
    /// Stores a value under a key, replacing any previous value.
    /// </summary>
    /// <remarks>
    /// This only updates memory and is cheap enough to call on every change; writing to disk happens later.
    /// The value is serialized when it is saved, not now, so don't mutate it afterwards: prefer immutable types such as records.
    /// </remarks>
    /// <typeparam name="T">The type of the value. It must be serializable with System.Text.Json.</typeparam>
    /// <param name="key">
    /// A key that identifies this value across restarts. Use a fixed GUID that is unique to your plugin and never changes.
    /// </param>
    /// <param name="value">The value to store.</param>
    void Write<T>(Guid key, T value);

    /// <summary>
    /// Reads the value stored under a key, either by an earlier <see cref="Write{T}"/> in this session or by a previous session.
    /// </summary>
    /// <remarks>
    /// Read with the same type the value was written with. If the stored value can't be deserialized as
    /// <typeparamref name="T"/>, for example because the type has changed since it was saved, a warning is logged and
    /// <c>false</c> is returned.
    /// </remarks>
    /// <typeparam name="T">The type the value was written with.</typeparam>
    /// <param name="key">The key the value was written with.</param>
    /// <param name="value">The stored value, if any.</param>
    /// <returns><c>true</c> if a value was found and could be read, <c>false</c> otherwise.</returns>
    bool TryRead<T>(Guid key, [MaybeNullWhen(false)] out T value);
}
