using TargetCS_Gaming.org.Services;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class UpdateScriptBuilderTests
{
    [Fact]
    public void WaitsForProcessIdAndUsesQuotedPaths()
    {
        var script = UpdateScriptBuilder.Build(42, @"C:\Temp\new.exe", @"C:\Games\My App\app.exe", @"C:\Logs\update.log");

        Assert.Contains("set \"TARGET_PID=42\"", script);
        Assert.Contains("set \"NEW_EXE=C:\\Temp\\new.exe\"", script);
        Assert.Contains("set \"CURRENT_EXE=C:\\Games\\My App\\app.exe\"", script);
        Assert.Contains("PID eq %TARGET_PID%", script);
        Assert.Contains("chcp 65001", script);
    }

    [Fact]
    public void UsesWindowsLineEndings()
    {
        var script = UpdateScriptBuilder.Build(7, @"C:\a\n.exe", @"C:\a\c.exe", @"C:\a\l.log");

        var bareLineFeeds = script.Where((c, i) => c == '\n' && (i == 0 || script[i - 1] != '\r')).Count();
        Assert.Equal(0, bareLineFeeds);
    }

    [Fact]
    public void RejectsPathsThatCouldInjectCommands()
    {
        Assert.Throws<ArgumentException>(() => UpdateScriptBuilder.Build(1, "C:\\a\" & del x", "C:\\b.exe", "C:\\l.log"));
        Assert.Throws<ArgumentException>(() => UpdateScriptBuilder.Build(1, "C:\\a%PATH%.exe", "C:\\b.exe", "C:\\l.log"));
        Assert.Throws<ArgumentException>(() => UpdateScriptBuilder.Build(1, "C:\\a\r\nname.exe", "C:\\b.exe", "C:\\l.log"));
    }

    [Fact]
    public void RejectsInvalidProcessId()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UpdateScriptBuilder.Build(0, "C:\\a.exe", "C:\\b.exe", "C:\\l.log"));
    }
}
