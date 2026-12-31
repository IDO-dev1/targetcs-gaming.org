using TargetCS_Gaming.org.Services;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class GameDetectorTests
{
    [Fact]
    public void ParsesLibraryPathsWithEscapedBackslashes()
    {
        var lines = new[]
        {
            "\"libraryfolders\"",
            "{",
            "\t\"0\"",
            "\t{",
            "\t\t\"path\"\t\t\"C:\\\\Program Files (x86)\\\\Steam\"",
            "\t}",
            "\t\"1\"",
            "\t{",
            "\t\t\"path\"\t\t\"D:\\\\SteamLibrary\"",
            "\t}",
            "}"
        };

        var paths = GameDetector.ParseLibraryFolders(lines);

        Assert.Equal(2, paths.Count);
        Assert.Equal("C:\\Program Files (x86)\\Steam", paths[0]);
        Assert.Equal("D:\\SteamLibrary", paths[1]);
    }

    [Fact]
    public void ModFolderNeedsLiblist()
    {
        using var dir = new TempDir();
        Assert.False(GameDetector.IsValidModFolder(dir.Root));

        File.WriteAllText(dir.Combine("liblist.gam"), "game \"Counter-Strike\"");
        Assert.True(GameDetector.IsValidModFolder(dir.Root));
        Assert.False(GameDetector.IsValidModFolder(null));
    }
}
