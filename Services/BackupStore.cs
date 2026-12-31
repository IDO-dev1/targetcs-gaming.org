using System.Globalization;

namespace TargetCS_Gaming.org.Services;

/// <summary>
/// Keeps an original copy ("stock") of a file, plus a capped history of snapshots taken before each change.
/// </summary>
public static class BackupStore
{
    public const int DefaultKeep = 5;

    public static string StockPath(string target) => target + ".stock";

    /// <summary>Saves the very first version of the file as the original. Never overwritten.</summary>
    public static void EnsureStock(string target)
    {
        var stock = StockPath(target);
        if (!File.Exists(stock) && File.Exists(target))
            File.Copy(target, stock, overwrite: false);
    }

    /// <summary>Copies the current file into the history and prunes old snapshots.</summary>
    public static string Snapshot(string target, int keep = DefaultKeep)
    {
        if (!File.Exists(target))
            throw new FileNotFoundException("Nothing to back up.", target);

        var directory = Path.GetDirectoryName(target) ?? ".";
        var name = Path.GetFileName(target);
        // Zero-padded ticks sort chronologically by name, independent of file timestamps.
        var stamp = DateTime.UtcNow.Ticks.ToString("D19", CultureInfo.InvariantCulture);

        var destination = Path.Combine(directory, $"{name}.backup_{stamp}");
        var counter = 1;
        while (File.Exists(destination))
            destination = Path.Combine(directory, $"{name}.backup_{stamp}_{counter++}");

        File.Copy(target, destination, overwrite: false);
        Prune(target, keep);
        return destination;
    }

    /// <summary>Snapshots, newest first.</summary>
    public static IReadOnlyList<string> History(string target)
    {
        var directory = Path.GetDirectoryName(target) ?? ".";
        if (!Directory.Exists(directory))
            return Array.Empty<string>();

        var name = Path.GetFileName(target);
        return Directory.GetFiles(directory, name + ".backup_*")
            .OrderByDescending(f => Path.GetFileName(f), StringComparer.Ordinal)
            .ToList();
    }

    public static void Prune(string target, int keep = DefaultKeep)
    {
        foreach (var old in History(target).Skip(keep))
        {
            try
            {
                File.Delete(old);
            }
            catch (IOException)
            {
            }
        }
    }
}
