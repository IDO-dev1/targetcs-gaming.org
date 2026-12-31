using TargetCS_Gaming.org.Helpers;

namespace TargetCS_Gaming.org.Services.Mods;

/// <summary>
/// The rules for what a mod archive may contain. Only data assets are allowed.
/// Code (.dll, .exe, .gam), configs (.cfg) and menu scripts (.res) are refused, because the game
/// runs commands from them and a catalog or host compromise would otherwise run code on players' PCs.
/// </summary>
public static class ModPolicy
{
    public static readonly IReadOnlyList<string> GameFolders = new[] { "cstrike", "czero" };

    private static readonly IReadOnlyDictionary<string, string[]> AllowedExtensionsByFolder =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["sprites"] = new[] { ".spr" },
            ["sound"] = new[] { ".wav" },
            ["models"] = new[] { ".mdl" },
            ["gfx"] = new[] { ".bmp", ".tga" },
            ["maps"] = new[] { ".bsp" },
            ["media"] = new[] { ".avi", ".mpg" },
        };

    private static readonly HashSet<string> ReservedWindowsNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>Checks one archive entry name. On success, returns the normalized "game/folder/.../file" path.</summary>
    public static bool TryValidatePath(string entryName, out string relativePath, out string reason)
    {
        relativePath = string.Empty;
        reason = string.Empty;

        if (string.IsNullOrEmpty(entryName))
        {
            reason = "empty name";
            return false;
        }

        if (entryName.Contains('\\') || entryName.Contains(':') || entryName.Contains('\0') || entryName.StartsWith('/'))
        {
            reason = "absolute or non-portable path";
            return false;
        }

        var parts = entryName.Split('/');

        if (parts.Any(p => p.Length == 0 || p == "." || p == ".."))
        {
            reason = "path traversal or empty segment";
            return false;
        }

        if (parts.Length < 3)
        {
            reason = "must be <game>/<folder>/<file>";
            return false;
        }

        if (!GameFolders.Contains(parts[0], StringComparer.OrdinalIgnoreCase))
        {
            reason = $"game folder '{parts[0]}' is not allowed";
            return false;
        }

        if (!AllowedExtensionsByFolder.TryGetValue(parts[1], out var allowedExtensions))
        {
            reason = $"folder '{parts[1]}' is not an allowed asset folder";
            return false;
        }

        foreach (var segment in parts)
        {
            if (segment.EndsWith('.') || segment.EndsWith(' '))
            {
                reason = "name ends with a dot or space";
                return false;
            }

            var baseName = segment.Split('.')[0];
            if (ReservedWindowsNames.Contains(baseName))
            {
                reason = $"'{baseName}' is a reserved Windows name";
                return false;
            }
        }

        var extension = Path.GetExtension(parts[^1]);
        if (!allowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            reason = $"file type '{extension}' is not allowed in '{parts[1]}'";
            return false;
        }

        relativePath = string.Join('/', parts);
        return true;
    }

    /// <summary>Joins a validated relative path under root and confirms the result stays inside root.</summary>
    public static string ResolveInside(string root, string relativePath)
    {
        var rootFull = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(rootFull, relativePath.Replace('/', Path.DirectorySeparatorChar)));

        if (!full.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("A file would be written outside the game folder.");

        return full;
    }
}
