namespace TargetCS_Gaming.org.Helpers;

public static class FileOps
{
    public static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Keeps only letters, digits, '.', '-' and '_' so a name can't carry path or script syntax.</summary>
    public static string SafeFileName(string? name, string fallback)
    {
        var cleaned = new string((name ?? string.Empty)
            .Where(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_')
            .ToArray());

        if (cleaned.Length == 0 || cleaned.StartsWith('.') || cleaned.Length > 100)
            return fallback;

        return cleaned;
    }
}
