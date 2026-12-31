using System.Formats.Tar;
using TargetCS_Gaming.org.Services.Mods;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class ModInstallerTests
{
    [Fact]
    public async Task ExtractorRefusesLinks()
    {
        using var dir = new TempDir();
        var archive = ModTestKit.Tar(dir, "evil.tar", false,
            ("cstrike/sprites/link.spr", TarEntryType.SymbolicLink, Array.Empty<byte>()));

        Assert.Throws<InvalidDataException>(() =>
            new ModArchiveExtractor().Extract(archive, gzip: false, dir.Combine("stage")));
    }

    [Fact]
    public void ExtractorRefusesTraversalEntries()
    {
        using var dir = new TempDir();
        var archive = ModTestKit.Tar(dir, "evil.tar", false, ModTestKit.Entry("../escape.spr", "x"));

        Assert.Throws<InvalidDataException>(() =>
            new ModArchiveExtractor().Extract(archive, gzip: false, dir.Combine("stage")));
        Assert.False(File.Exists(dir.Combine("escape.spr")));
    }

    [Fact]
    public void ExtractorEnforcesSizeLimits()
    {
        using var dir = new TempDir();
        var archive = ModTestKit.Tar(dir, "big.tar.gz", true,
            ModTestKit.Entry("cstrike/sprites/a.spr", new string('x', 5000)));

        var extractor = new ModArchiveExtractor { MaxFileBytes = 1000 };
        Assert.Throws<InvalidDataException>(() => extractor.Extract(archive, gzip: true, dir.Combine("stage")));
    }

    [Fact]
    public void ExtractorReadsGzipArchives()
    {
        using var dir = new TempDir();
        var archive = ModTestKit.Tar(dir, "ok.tar.gz", true, ModTestKit.Entry("cstrike/sprites/hud.spr", "data"));

        var staged = new ModArchiveExtractor().Extract(archive, gzip: true, dir.Combine("stage"));

        Assert.Single(staged);
        Assert.Equal("cstrike/sprites/hud.spr", staged[0].RelativePath);
    }

    [Fact]
    public void InstallCreatesFilesAndUninstallRemovesThem()
    {
        using var dir = new TempDir();
        var gameRoot = ModTestKit.CreateGameRoot(dir);
        var archive = ModTestKit.Tar(dir, "a.tar", false, ModTestKit.Entry("cstrike/sprites/a.spr", "A"));
        var installer = new ModInstaller(dir.Combine("data"));

        installer.Install(ModTestKit.Mod("mod-a", archive), archive, gameRoot);
        Assert.True(File.Exists(Path.Combine(gameRoot, "cstrike", "sprites", "a.spr")));

        var left = installer.Uninstall("mod-a");

        Assert.Empty(left);
        Assert.False(File.Exists(Path.Combine(gameRoot, "cstrike", "sprites", "a.spr")));
        Assert.Empty(installer.InstalledMods);
    }

    [Fact]
    public void UninstallRestoresReplacedOriginal()
    {
        using var dir = new TempDir();
        var gameRoot = ModTestKit.CreateGameRoot(dir);
        var original = Path.Combine(gameRoot, "cstrike", "sprites", "hud.spr");
        File.WriteAllText(original, "ORIGINAL");

        var archive = ModTestKit.Tar(dir, "hud.tar", false, ModTestKit.Entry("cstrike/sprites/hud.spr", "MOD"));
        var installer = new ModInstaller(dir.Combine("data"));

        installer.Install(ModTestKit.Mod("hud", archive), archive, gameRoot);
        Assert.Equal("MOD", File.ReadAllText(original));

        installer.Uninstall("hud");
        Assert.Equal("ORIGINAL", File.ReadAllText(original));
    }

    [Fact]
    public void FileEditedAfterInstallIsLeftAlone()
    {
        using var dir = new TempDir();
        var gameRoot = ModTestKit.CreateGameRoot(dir);
        var archive = ModTestKit.Tar(dir, "a.tar", false, ModTestKit.Entry("cstrike/sprites/a.spr", "A"));
        var installer = new ModInstaller(dir.Combine("data"));
        installer.Install(ModTestKit.Mod("mod-a", archive), archive, gameRoot);

        var path = Path.Combine(gameRoot, "cstrike", "sprites", "a.spr");
        File.WriteAllText(path, "USER EDIT");

        var left = installer.Uninstall("mod-a");

        Assert.Single(left);
        Assert.Equal("USER EDIT", File.ReadAllText(path));
    }

    [Fact]
    public void ConflictingFileBlocksSecondMod()
    {
        using var dir = new TempDir();
        var gameRoot = ModTestKit.CreateGameRoot(dir);
        var first = ModTestKit.Tar(dir, "one.tar", false, ModTestKit.Entry("cstrike/sprites/shared.spr", "1"));
        var second = ModTestKit.Tar(dir, "two.tar", false, ModTestKit.Entry("cstrike/sprites/shared.spr", "2"));
        var installer = new ModInstaller(dir.Combine("data"));
        installer.Install(ModTestKit.Mod("one", first), first, gameRoot);

        Assert.Throws<InvalidOperationException>(() =>
            installer.Install(ModTestKit.Mod("two", second), second, gameRoot));
        Assert.Equal("1", File.ReadAllText(Path.Combine(gameRoot, "cstrike", "sprites", "shared.spr")));
    }

    [Fact]
    public void DeclaredConflictBlocksInstall()
    {
        using var dir = new TempDir();
        var gameRoot = ModTestKit.CreateGameRoot(dir);
        var first = ModTestKit.Tar(dir, "one.tar", false, ModTestKit.Entry("cstrike/sprites/one.spr", "1"));
        var second = ModTestKit.Tar(dir, "two.tar", false, ModTestKit.Entry("cstrike/sprites/two.spr", "2"));
        var installer = new ModInstaller(dir.Combine("data"));
        installer.Install(ModTestKit.Mod("one", first), first, gameRoot);

        Assert.Throws<InvalidOperationException>(() =>
            installer.Install(ModTestKit.Mod("two", second, "one"), second, gameRoot));
    }

    [Fact]
    public void FailedInstallRollsBackEverythingItWrote()
    {
        using var dir = new TempDir();
        var gameRoot = ModTestKit.CreateGameRoot(dir);

        // The second file's destination is a folder, so the install must fail after the first file was written.
        Directory.CreateDirectory(Path.Combine(gameRoot, "cstrike", "sprites", "blocked.spr"));

        var archive = ModTestKit.Tar(dir, "bad.tar", false,
            ModTestKit.Entry("cstrike/sprites/first.spr", "1"),
            ModTestKit.Entry("cstrike/sprites/blocked.spr", "2"));
        var installer = new ModInstaller(dir.Combine("data"));

        Assert.ThrowsAny<Exception>(() => installer.Install(ModTestKit.Mod("bad", archive), archive, gameRoot));

        Assert.False(File.Exists(Path.Combine(gameRoot, "cstrike", "sprites", "first.spr")));
        Assert.Empty(installer.InstalledMods);
    }

    [Fact]
    public void DisableAndEnableRoundTrip()
    {
        using var dir = new TempDir();
        var gameRoot = ModTestKit.CreateGameRoot(dir);
        var archive = ModTestKit.Tar(dir, "a.tar", false, ModTestKit.Entry("cstrike/sprites/a.spr", "A"));
        var installer = new ModInstaller(dir.Combine("data"));
        installer.Install(ModTestKit.Mod("mod-a", archive), archive, gameRoot);
        var path = Path.Combine(gameRoot, "cstrike", "sprites", "a.spr");

        installer.Disable("mod-a");
        Assert.False(File.Exists(path));
        Assert.False(installer.InstalledMods.Single().Enabled);

        installer.Enable("mod-a");
        Assert.Equal("A", File.ReadAllText(path));
        Assert.True(installer.InstalledMods.Single().Enabled);
        Assert.Single(installer.InstalledMods);
    }

    [Fact]
    public void FailedEnableKeepsModDisabled()
    {
        using var dir = new TempDir();
        var gameRoot = ModTestKit.CreateGameRoot(dir);
        var archive = ModTestKit.Tar(dir, "a.tar", false, ModTestKit.Entry("cstrike/sprites/a.spr", "A"));
        var installer = new ModInstaller(dir.Combine("data"));
        installer.Install(ModTestKit.Mod("mod-a", archive), archive, gameRoot);
        installer.Disable("mod-a");

        // Put a folder where the file should go, so the enable fails.
        Directory.CreateDirectory(Path.Combine(gameRoot, "cstrike", "sprites", "a.spr"));

        Assert.ThrowsAny<Exception>(() => installer.Enable("mod-a"));
        Assert.Single(installer.InstalledMods);
        Assert.False(installer.InstalledMods.Single().Enabled);
    }

    [Fact]
    public async Task DownloadRejectsPlainHttp()
    {
        using var dir = new TempDir();
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            TargetCS_Gaming.org.Services.Mods.ModDownloader.DownloadVerifiedAsync(
                "http://example.com/a.tar", new string('a', 64), dir.Combine("a.tar")));
    }
}
