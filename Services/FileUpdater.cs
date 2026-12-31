using System.Text;
using TargetCS_Gaming.org.Helpers;

namespace TargetCS_Gaming.org.Services;

public class FileUpdater
{
    /// <summary>Downloads a menu file into a temp folder. Nothing is written to the game folder here.</summary>
    public async Task<string> DownloadFileAsync(string url, string temporaryDirectory, CancellationToken cancellationToken = default)
    {
        if (!UrlSafety.TryGetWebUrl(url, requireHttps: true, out var uri))
            throw new InvalidDataException("The game menu link must be an HTTPS address.");

        Directory.CreateDirectory(temporaryDirectory);

        var fileName = FileOps.SafeFileName(Path.GetFileName(uri.AbsolutePath), "GameMenu.res");
        var destination = Path.Combine(temporaryDirectory, $"{Guid.NewGuid():N}_{fileName}");

        try
        {
            using var cts = AppHttp.CreateTimeout(TimeSpan.FromMinutes(2), cancellationToken);
            using var response = await AppHttp.Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cts.Token);
            response.EnsureSuccessStatusCode();

            var bytes = await AppHttp.ReadCappedAsync(response.Content, ResFileValidator.MaxBytes, cts.Token);

            if (!ResFileValidator.IsValidBytes(bytes))
                throw new InvalidDataException("The downloaded game menu did not look valid, so it was not used.");

            await File.WriteAllBytesAsync(destination, bytes, cts.Token);
            return destination;
        }
        catch
        {
            FileOps.TryDelete(destination);
            throw;
        }
    }

    /// <summary>Saves the original (once) and a snapshot of the current file before it is changed.</summary>
    public string Backup(string target)
    {
        if (!File.Exists(target))
            throw new FileNotFoundException("Target file does not exist.", target);

        BackupStore.EnsureStock(target);
        return BackupStore.Snapshot(target);
    }

    /// <summary>Replaces the target in one rename, so a failure never leaves it missing.</summary>
    public void Replace(string source, string target)
    {
        var directory = Path.GetDirectoryName(target);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        var tempTarget = target + ".tmp";
        File.Copy(source, tempTarget, overwrite: true);
        File.Move(tempTarget, target, overwrite: true);
    }

    /// <summary>Restores the original menu. The current version is snapshotted first, so this can be undone.</summary>
    public void Restore(string target)
    {
        var stock = BackupStore.StockPath(target);
        if (!File.Exists(stock))
            throw new FileNotFoundException("No original copy was saved for this file yet.", stock);

        if (File.Exists(target))
            BackupStore.Snapshot(target);

        Replace(stock, target);
    }

    /// <summary>Goes back to the version before the most recent change, consuming that snapshot.</summary>
    public void UndoLast(string target)
    {
        var latest = BackupStore.History(target).FirstOrDefault()
            ?? throw new FileNotFoundException("There is no earlier version to go back to.", target);

        Replace(latest, target);
        FileOps.TryDelete(latest);
    }
}
