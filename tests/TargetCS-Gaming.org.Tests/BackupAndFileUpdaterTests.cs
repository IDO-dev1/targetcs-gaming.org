using TargetCS_Gaming.org.Services;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class BackupAndFileUpdaterTests
{
    private static string Read(string path) => File.ReadAllText(path);

    [Fact]
    public void RestoreReturnsToOriginalEvenAfterSeveralUpdates()
    {
        using var dir = new TempDir();
        var target = dir.Combine("GameMenu.res");
        var updater = new FileUpdater();

        File.WriteAllText(target, "original");

        updater.Backup(target);
        File.WriteAllText(target, "v1");
        updater.Backup(target);
        File.WriteAllText(target, "v2");

        updater.Restore(target);
        Assert.Equal("original", Read(target));
    }

    [Fact]
    public void RestoreCanBeUndone()
    {
        using var dir = new TempDir();
        var target = dir.Combine("GameMenu.res");
        var updater = new FileUpdater();

        File.WriteAllText(target, "original");
        updater.Backup(target);
        File.WriteAllText(target, "custom");

        updater.Restore(target);
        Assert.Equal("original", Read(target));

        updater.UndoLast(target);
        Assert.Equal("custom", Read(target));
    }

    [Fact]
    public void UndoWalksBackOneVersionAtATime()
    {
        using var dir = new TempDir();
        var target = dir.Combine("GameMenu.res");
        var updater = new FileUpdater();

        File.WriteAllText(target, "v0");
        updater.Backup(target);
        File.WriteAllText(target, "v1");
        updater.Backup(target);
        File.WriteAllText(target, "v2");

        updater.UndoLast(target);
        Assert.Equal("v1", Read(target));

        updater.UndoLast(target);
        Assert.Equal("v0", Read(target));
    }

    [Fact]
    public void HistoryIsCapped()
    {
        using var dir = new TempDir();
        var target = dir.Combine("GameMenu.res");
        var updater = new FileUpdater();
        File.WriteAllText(target, "start");

        for (var i = 0; i < 8; i++)
        {
            File.WriteAllText(target, $"v{i}");
            updater.Backup(target);
        }

        Assert.Equal(BackupStore.DefaultKeep, BackupStore.History(target).Count);
    }

    [Fact]
    public void ReplaceLeavesNoTempFile()
    {
        using var dir = new TempDir();
        var source = dir.Combine("new.res");
        var target = dir.Combine("resource", "GameMenu.res");
        File.WriteAllText(source, "new");

        new FileUpdater().Replace(source, target);

        Assert.Equal("new", Read(target));
        Assert.False(File.Exists(target + ".tmp"));
    }

    [Fact]
    public void RestoreFailsCleanlyWithoutStock()
    {
        using var dir = new TempDir();
        var target = dir.Combine("GameMenu.res");
        File.WriteAllText(target, "x");

        Assert.Throws<FileNotFoundException>(() => new FileUpdater().Restore(target));
    }

    [Fact]
    public async Task DownloadRejectsPlainHttp()
    {
        using var dir = new TempDir();
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            new FileUpdater().DownloadFileAsync("http://example.com/GameMenu.res", dir.Root));
    }
}
