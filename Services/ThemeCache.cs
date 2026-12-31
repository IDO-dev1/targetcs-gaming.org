using System.Security.Cryptography;
using System.Text;

namespace TargetCS_Gaming.org.Services;

/// <summary>Builds a safe cache file name. The manifest's theme name never reaches the file system.</summary>
public static class ThemeCache
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".bmp", ".gif"
    };

    public static string FileNameFor(string themeName, string backgroundUrl)
    {
        var key = $"{themeName}|{backgroundUrl}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..32].ToLowerInvariant();

        var extension = ".png";
        if (Uri.TryCreate(backgroundUrl, UriKind.Absolute, out var uri))
        {
            var candidate = Path.GetExtension(uri.AbsolutePath);
            if (AllowedExtensions.Contains(candidate))
                extension = candidate.ToLowerInvariant();
        }

        return hash + extension;
    }
}
