using TargetCS_Gaming.org.Services;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class SelfUpdateTests
{
    [Fact]
    public void OnlyUpgradesAreOffered()
    {
        Assert.True(SelfUpdateService.IsNewVersionAvailable("1.0.0", "1.0.1"));
        Assert.True(SelfUpdateService.IsNewVersionAvailable("1.0.0", "v1.1.0"));
        Assert.False(SelfUpdateService.IsNewVersionAvailable("1.0.0", "1.0.0"));
        Assert.False(SelfUpdateService.IsNewVersionAvailable("1.2.0", "1.1.9"));
        Assert.False(SelfUpdateService.IsNewVersionAvailable("1.0.0", "not-a-version"));
    }

    [Fact]
    public async Task RefusesUpdateWithoutChecksum()
    {
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            new SelfUpdateService().DownloadUpdateAsync("https://example.com/app.exe", "short"));
    }

    [Fact]
    public async Task RefusesPlainHttpUpdate()
    {
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            new SelfUpdateService().DownloadUpdateAsync("http://example.com/app.exe", new string('a', 64)));
    }
}
