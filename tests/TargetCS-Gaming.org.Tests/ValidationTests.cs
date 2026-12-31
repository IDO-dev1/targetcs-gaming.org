using TargetCS_Gaming.org.Helpers;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class ValidationTests
{
    [Fact]
    public void ParsesHostAndPort()
    {
        Assert.True(Validation.TryParseServerAddress("1.2.3.4:27016", out var host, out var port));
        Assert.Equal("1.2.3.4", host);
        Assert.Equal(27016, port);
    }

    [Fact]
    public void UsesDefaultPortWhenMissing()
    {
        Assert.True(Validation.TryParseServerAddress("example.com", out _, out var port));
        Assert.Equal(27015, port);
    }

    [Fact]
    public void RejectsBadAddresses()
    {
        foreach (var bad in new[] { "", "   ", "bad host!:27015", "1.2.3.4:0", "1.2.3.4:70000", "1.2.3.4:", "1.2.3.4\"; rm", "http://x.com:27015" })
        {
            Assert.False(Validation.TryParseServerAddress(bad, out _, out _));
        }
    }

    [Fact]
    public void NormalizesCaseForComparison()
    {
        Assert.Equal("example.com:27016", Validation.NormalizeAddress("Example.COM", 27016));
    }

    [Fact]
    public void SanitizesControlCharactersInNames()
    {
        Assert.Equal("ABC", Validation.SanitizeServerName("A\tB\r\nC", "fallback"));
        Assert.Equal("fallback", Validation.SanitizeServerName("\r\n", "fallback"));
    }

    [Fact]
    public void LimitsNameLength()
    {
        var name = Validation.SanitizeServerName(new string('x', 200), "fallback");
        Assert.Equal(Validation.MaxServerNameLength, name.Length);
    }

    [Fact]
    public void ChecksSha256Format()
    {
        Assert.True(Validation.IsSha256(new string('a', 64)));
        Assert.False(Validation.IsSha256(new string('a', 63)));
        Assert.False(Validation.IsSha256(new string('g', 64)));
        Assert.False(Validation.IsSha256(null));
    }
}
