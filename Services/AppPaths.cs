namespace TargetCS_Gaming.org.Services;

public static class AppPaths
{
    private static readonly string DataRoot = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "TargetCS-Gaming.org");

    public static string DataDirectory => DataRoot;
    public static string SettingsFile => Path.Combine(DataRoot, "settings.json");
    public static string LogsDirectory => Path.Combine(DataRoot, "logs");
    public static string ThemesDirectory => Path.Combine(DataRoot, "Themes");
    public static string TempDirectory => Path.Combine(Path.GetTempPath(), "TargetCS-Gaming.org");
    public static string SelfUpdateDirectory => Path.Combine(Path.GetTempPath(), "TargetCS-Gaming.org-SelfUpdate");
}
