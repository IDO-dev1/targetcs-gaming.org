using TargetCS_Gaming.org.Services;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class ResFileValidatorTests
{
    [Fact]
    public void AcceptsWellFormedMenu()
    {
        Assert.True(ResFileValidator.IsValidText("\"GameMenu\"\n{\n  \"Button\" { \"x\" \"y\" }\n}\n"));
    }

    [Fact]
    public void RejectsHtmlErrorPage()
    {
        Assert.False(ResFileValidator.IsValidText("<html><body>404</body></html>"));
        Assert.False(ResFileValidator.IsValidText("  <!DOCTYPE html>{\"}"));
    }

    [Fact]
    public void RejectsUnbalancedBraces()
    {
        Assert.False(ResFileValidator.IsValidText("\"a\" { \"b\" }}"));
        Assert.False(ResFileValidator.IsValidText("\"a\" { \"b\""));
    }

    [Fact]
    public void RejectsBinaryData()
    {
        Assert.False(ResFileValidator.IsValidBytes(new byte[] { 0x7B, 0x22, 0x00, 0x7D }));
        Assert.False(ResFileValidator.IsValidBytes(Array.Empty<byte>()));
    }
}
