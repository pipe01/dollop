namespace Dollop.API;

/// <summary>
/// Provides the absolute paths of the directories and files used by Dollop, following each platform's conventions.
/// </summary>
public interface IDollopPaths
{
    /// <summary>
    /// The directory Dollop is installed in. It may not be writable, so don't store anything here.
    /// </summary>
    string InstallDir { get; }

    /// <summary>
    /// The per-user directory for configuration files. Created if it doesn't exist.
    /// </summary>
    string ConfigDir { get; }

    /// <summary>
    /// The per-user directory for persistent application data. Created if it doesn't exist.
    /// </summary>
    string DataDir { get; }

    /// <summary>
    /// The per-user directory for data that can be safely deleted and regenerated. Created if it doesn't exist.
    /// </summary>
    string CacheDir { get; }

    /// <summary>
    /// The per-user directory for log files. Not guaranteed to exist.
    /// </summary>
    string LogDir { get; }

    /// <summary>
    /// The path to the application's icon, in ICO format. Located in <see cref="InstallDir"/>.
    /// </summary>
    string IconFile { get; }

    /// <summary>
    /// The path to the JSON file that stores the user's settings. Located in <see cref="ConfigDir"/>.
    /// Not guaranteed to exist. Plugins should use <see cref="ISettingsSection{T}"/> instead of accessing it directly.
    /// </summary>
    string SettingsFile { get; }
}
