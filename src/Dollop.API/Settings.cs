using System.Text.Json.Nodes;

namespace Dollop.API;

/// <summary>
/// Represents Dollop's entire settings file.
/// </summary>
public interface ISettingsFile
{
    /// <summary>
    /// Gets a section within the file.
    /// </summary>
    /// <param name="name">The key of the section object.</param>
    /// <remarks>
    /// In most cases, plugin developers should instead use <see cref="ISettingsSection{T}"/>.
    /// This method is only useful for reading and writing sections that are not known at compile time.
    /// </remarks>
    /// <returns>A <see cref="JsonObject"/> representing the section's contents, or <c>null</c> if not present.</returns>
    JsonObject? GetSection(string name);

    /// <summary>
    /// Writes a section into the file.
    /// </summary>
    /// <remarks>
    /// In most cases, plugin developers should instead use <see cref="ISettingsSection{T}"/>.
    /// This method is only useful for reading and writing sections that are not known at compile time.
    /// </remarks>
    /// <typeparam name="T">The type of the section's content.</typeparam>
    /// <param name="name">The key of the section object.</param>
    /// <param name="value">The value that will be written to the section.</param>
    void WriteSection<T>(string name, T value);
}

/// <summary>
/// This interface may optionally be implemented by the type argument of a <see cref="ISettingsSection{T}"/> to manually set its
/// section name, otherwise its type name will be used.
/// </summary>
public interface ISettingsObject
{
    /// <summary>
    /// Gets the name of the section in the settings file that this object represents, which will be prefixed with the plugin's assembly name.
    /// </summary>
    abstract static string SectionName { get; }
}

/// <summary>
/// Represents a section of the settings file that can be read and written to.
/// To get an instance of this interface you should inject one into your class, see the example.
/// </summary>
/// <example>
/// <code>
///     record MySettings(bool Enabled, int SomeValue);
/// 
///     class MyClass(ISettingsSection&lt;MySettings&gt; Settings)
///     {
///         public void Print()
///         {
///             Console.WriteLine("Currently enabled: " + Settings.Current.Enabled);
///         }
/// 
///         public void Disable()
///         {
///             Settings.Update(s => s with { Enabled = false });
///         }
///     }
/// </code>
/// </example>
/// <typeparam name="T">The type of the section's content.</typeparam>
public interface ISettingsSection<T> where T : new()
{
    /// <summary>
    /// Gets the current value of the section.
    /// If the section is not present in the file, a new instance of <typeparamref name="T"/> will be returned.
    /// </summary>
    T Current { get; }

    /// <summary>
    /// Fires when the section's value is updated, either by this instance or by another instance of <see cref="ISettingsSection{T}"/> for the same section.
    /// </summary>
    event Action<T> Updated;

    /// <summary>
    /// Updates the section's value by applying a mutator function to the current value.
    /// </summary>
    /// <example>
    /// <code>
    ///     Settings.Update(s => s with { Enabled = false });
    /// </code>
    /// </example>
    /// <param name="mutator">The function to apply to the current value.</param>
    void Update(Func<T, T> mutator);
}
