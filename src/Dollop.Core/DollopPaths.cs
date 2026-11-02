namespace Dollop.Core;

public static class DollopPaths
{
    public const string AppName = "dollop";

    public static string ConfigDir =>
        Ensure(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName));

    public static string DataDir =>
        Ensure(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName));

    public static string SettingsFile => Path.Combine(ConfigDir, "settings.json");

    private static string Ensure(string dir)
    {
        Directory.CreateDirectory(dir);
        return dir;
    }
}
