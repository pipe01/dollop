using Dollop.API;

namespace Dollop;

public class DollopPaths : IDollopPaths
{
    public static DollopPaths Instance { get; } = new();

    private DollopPaths() { }

    public const string AppName =
#if DEBUG
        "dollop-debug";
#else
        "dollop";
#endif

    public string InstallDir { get; } = AppContext.BaseDirectory;

    public string ConfigDir =>
        Ensure(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName));

    public string DataDir =>
        Ensure(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName));

    public string CacheDir => Ensure(GetCacheDir());

    public string LogDir => GetLogDir();

    public string SettingsFile => Path.Combine(ConfigDir, "settings.json");

    public string IconFile => Path.Combine(InstallDir, "icon.ico");

    private static string Ensure(string dir)
    {
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static string GetCacheDir()
    {
        string baseDir;

        if (OperatingSystem.IsWindows())
        {
            baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        }
        else if (OperatingSystem.IsMacOS())
        {
            baseDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library", "Caches");
        }
        else // Linux and other Unix
        {
            string? xdg = Environment.GetEnvironmentVariable("XDG_CACHE_HOME");
            baseDir = !string.IsNullOrEmpty(xdg)
                ? xdg
                : Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    ".cache");
        }

        return Path.Combine(baseDir, AppName);
    }

    private static string GetLogDir()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        if (OperatingSystem.IsWindows())
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                AppName, "logs");
        }

        if (OperatingSystem.IsMacOS())
        {
            return Path.Combine(home, "Library", "Logs", AppName);
        }

        // Linux and other Unix
        string? xdg = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        var baseDir = !string.IsNullOrEmpty(xdg) ? xdg : Path.Combine(home, ".local", "state");
        return Path.Combine(baseDir, AppName, "logs");
    }
}
