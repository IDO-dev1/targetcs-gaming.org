using System.Text;
using TargetCS_Gaming.org.Helpers;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class UrlAndHashTests
{
    [Fact]
    public void AcceptsHttpsOnly_WhenHttpsRequired()
    {
        Assert.True(UrlSafety.TryGetWebUrl("https://example.com/a.res", requireHttps: true, out _));
        Assert.False(UrlSafety.TryGetWebUrl("http://example.com/a.res", requireHttps: true, out _));
        Assert.True(UrlSafety.TryGetWebUrl("http://example.com/a.res", requireHttps: false, out _));
    }

    [Fact]
    public void RejectsOtherSchemesAndCredentials()
    {
        Assert.False(UrlSafety.TryGetWebUrl("file:///C:/Windows/notepad.exe", requireHttps: false, out _));
        Assert.False(UrlSafety.TryGetWebUrl("javascript:alert(1)", requireHttps: false, out _));
        Assert.False(UrlSafety.TryGetWebUrl("https://user:pass@example.com/", requireHttps: true, out _));
        Assert.False(UrlSafety.TryGetWebUrl("not a url", requireHttps: true, out _));
    }

    [Fact]
    public void ComputesSha256()
    {
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes("abc"));
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", Hashing.Sha256Of(stream));
    }

    [Fact]
    public void ComparesHashesIgnoringCase()
    {
        Assert.True(Hashing.Matches("ABCDEF", "abcdef"));
        Assert.False(Hashing.Matches("abcdef", "abcdeg"));
    }

    [Fact]
    public void SafeFileNameStripsSyntax()
    {
        Assert.Equal("evil.exe", FileOps.SafeFileName("ev&il\".exe", "fallback"));
        Assert.Equal("fallback", FileOps.SafeFileName("..", "fallback"));
        Assert.Equal("fallback", FileOps.SafeFileName("", "fallback"));
    }
}
