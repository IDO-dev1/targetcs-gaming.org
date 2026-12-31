using System.Reflection;

namespace TargetCS_Gaming.org.Services;

/// <summary>The app version comes from the project's Version property, so it is set in one place.</summary>
public static class AppInfo
{
    public static Version Version { get; } =
        Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0);

    public static string VersionString => Version.ToString(3);
}
