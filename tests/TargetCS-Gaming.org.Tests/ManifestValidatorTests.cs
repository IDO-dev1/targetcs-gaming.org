using TargetCS_Gaming.org.Models;
using TargetCS_Gaming.org.Services;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class ManifestValidatorTests
{
    private static UpdateManifest Manifest() => new()
    {
        Version = "2026.12.31",
        Cs16 = new GameUpdate { GameMenuUrl = "https://example.com/cs.res" },
        Czero = new GameUpdate { GameMenuUrl = "http://example.com/cz.res" },
        Servers = new List<ServerEntry>
        {
            new() { Name = "Good", Address = "1.2.3.4:27015" },
            new() { Name = "Dup", Address = "1.2.3.4" },
            new() { Name = "Bad", Address = "not valid!" }
        },
        FastDl = new FastDlManifest { Enabled = true, BaseUrl = "http://files.example.com" },
        SelfUpdate = new SelfUpdateManifest
        {
            Enabled = true,
            LatestVersion = "1.1.0",
            DownloadUrl = "https://example.com/app.exe",
            Sha256 = ""
        },
        Startup = new StartupOptions { AutoStart = true }
    };

    [Fact]
    public void DropsUnsafeEntriesAndReportsThem()
    {
        var manifest = Manifest();
        var warnings = ManifestValidator.Sanitize(manifest);

        Assert.Equal("", manifest.Czero.GameMenuUrl);
        Assert.Equal("https://example.com/cs.res", manifest.Cs16.GameMenuUrl);
        Assert.Single(manifest.Servers);
        Assert.Equal("1.2.3.4:27015", manifest.Servers[0].Address);
        Assert.False(manifest.FastDl.Enabled);
        Assert.False(manifest.SelfUpdate.Enabled);
        Assert.NotEmpty(warnings);
    }

    [Fact]
    public void SelfUpdateNeedsChecksum()
    {
        var manifest = Manifest();
        manifest.SelfUpdate.Sha256 = new string('a', 64);

        ManifestValidator.Sanitize(manifest);

        Assert.True(manifest.SelfUpdate.Enabled);
    }

    [Fact]
    public void RejectsMissingVersion()
    {
        var manifest = Manifest();
        manifest.Version = "  ";

        Assert.Throws<InvalidDataException>(() => ManifestValidator.Sanitize(manifest));
    }

    [Fact]
    public void ThemeCacheNameIsSafe()
    {
        var name = ThemeCache.FileNameFor("../../evil", "https://example.com/x/../bg.PNG");

        Assert.Matches("^[0-9a-f]{32}\\.png$", name);
    }
}
