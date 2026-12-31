using Microsoft.Win32;

namespace TargetCS_Gaming.org.Services;

public class GameDetector
{
    public string? DetectSteamRoot()
    {
        var candidates = new List<string>();

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var steamPath = key?.GetValue("SteamPath")?.ToString();

            if (!string.IsNullOrWhiteSpace(steamPath))
                candidates.Add(steamPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppLog.Warn($"Could not read Steam registry key: {ex.Message}");
        }

        candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
        candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam"));

        foreach (var candidate in candidates.Distinct())
        {
            if (Directory.Exists(candidate))
                return candidate;
        }

        return null;
    }

    public string? DetectHalfLife()
    {
        var steam = DetectSteamRoot();
        if (steam == null)
            return null;

        foreach (var library in GetSteamLibraries(steam))
        {
            var path = Path.Combine(library, "steamapps", "common", "Half-Life");
            if (Directory.Exists(path))
                return path;
        }

        return null;
    }

    public List<string> GetSteamLibraries(string steamRoot)
    {
        var result = new List<string> { steamRoot };

        var libraryFile = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(libraryFile))
            return result;

        try
        {
            foreach (var path in ParseLibraryFolders(File.ReadAllLines(libraryFile)))
            {
                if (Directory.Exists(path) && !result.Contains(path, StringComparer.OrdinalIgnoreCase))
                    result.Add(path);
            }
        }
        catch (IOException ex)
        {
            AppLog.Warn($"Could not read Steam library list: {ex.Message}");
        }

        return result;
    }

    /// <summary>Reads the "path" entries from libraryfolders.vdf. Does not check that the folders exist.</summary>
    public static IReadOnlyList<string> ParseLibraryFolders(IEnumerable<string> lines)
    {
        var paths = new List<string>();

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (!line.StartsWith("\"path\"", StringComparison.OrdinalIgnoreCase))
                continue;

            var parts = line.Split('"');
            if (parts.Length < 4)
                continue;

            var path = parts[3].Replace("\\\\", "\\");
            if (!string.IsNullOrWhiteSpace(path))
                paths.Add(path);
        }

        return paths;
    }

    /// <summary>GoldSrc mod folders always contain liblist.gam. Used to confirm a folder is a real install.</summary>
    public static bool IsValidModFolder(string? root) =>
        !string.IsNullOrWhiteSpace(root) && File.Exists(Path.Combine(root, "liblist.gam"));

    public string? FindServerBrowserFromHalfLife(string halfLifeRoot)
    {
        var candidates = new[]
        {
            Path.Combine(halfLifeRoot, "platform", "config", "ServerBrowser.vdf"),
            Path.Combine(halfLifeRoot, "config", "ServerBrowser.vdf"),
            Path.Combine(halfLifeRoot, "config", "rev_ServerBrowser.vdf")
        };

        return candidates.FirstOrDefault(File.Exists);
    }
}
