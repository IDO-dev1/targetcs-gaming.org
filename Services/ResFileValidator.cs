using System.Text;

namespace TargetCS_Gaming.org.Services;

/// <summary>Sanity checks so an error page or a truncated download never replaces a game menu.</summary>
public static class ResFileValidator
{
    public const int MaxBytes = 2 * 1024 * 1024;

    public static bool IsValidBytes(byte[] bytes)
    {
        if (bytes.Length == 0 || bytes.Length > MaxBytes)
            return false;

        if (Array.IndexOf(bytes, (byte)0) >= 0)
            return false;

        return IsValidText(Encoding.UTF8.GetString(bytes));
    }

    public static bool IsValidText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        if (text.Contains('\0'))
            return false;

        if (text.TrimStart().StartsWith('<') || text.Contains("<html", StringComparison.OrdinalIgnoreCase))
            return false;

        var depth = 0;
        foreach (var c in text)
        {
            if (c == '{')
                depth++;
            else if (c == '}')
                depth--;

            if (depth < 0)
                return false;
        }

        return depth == 0 && text.Contains('{') && text.Contains('"');
    }
}
