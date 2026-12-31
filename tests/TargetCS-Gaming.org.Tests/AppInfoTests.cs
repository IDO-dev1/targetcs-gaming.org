using TargetCS_Gaming.org.Services;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class AppInfoTests
{
    [Fact]
    public void VersionStringIsThreePartNumber()
    {
        Assert.Matches("^\\d+\\.\\d+\\.\\d+$", AppInfo.VersionString);
    }
}
