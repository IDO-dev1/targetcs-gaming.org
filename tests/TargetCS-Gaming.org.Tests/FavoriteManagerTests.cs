using TargetCS_Gaming.org.Models;
using TargetCS_Gaming.org.Services;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class FavoriteManagerTests
{
    private const string Vdf =
        "\"ServerBrowser\"\n{\n\t\"favorites\"\n\t{\n\t}\n}\n";

    private static ServerEntry S(string name, string address) => new() { Name = name, Address = address };

    [Fact]
    public void AddsNewServerAndSkipsDuplicates()
    {
        using var dir = new TempDir();
        var file = dir.Combine("ServerBrowser.vdf");
        File.WriteAllText(file, Vdf);
        var manager = new FavoriteManager();

        var added = manager.AddServers(file, new[] { S("One", "1.2.3.4:27015"), S("Dup", "1.2.3.4") });
        Assert.Equal(1, added);
        Assert.Equal(0, manager.AddServers(file, new[] { S("One", "1.2.3.4:27015") }));

        var text = File.ReadAllText(file);
        Assert.Contains("1.2.3.4:27015", text);
        Assert.Equal(1, CountOccurrences(text, "\"favorite\""));
    }

    [Fact]
    public void SubstringOfAnotherAddressIsNotADuplicate()
    {
        using var dir = new TempDir();
        var file = dir.Combine("ServerBrowser.vdf");
        File.WriteAllText(file, Vdf.Replace("\t}\n}", "\t\t\"favorite\" { \"address\" \"1.2.3.4:270150\" }\n\t}\n}"));

        var pending = new FavoriteManager().PendingAdditions(file, new[] { S("A", "1.2.3.4:27015") });

        Assert.Single(pending);
    }

    [Fact]
    public void SkipsInvalidAddresses()
    {
        using var dir = new TempDir();
        var file = dir.Combine("ServerBrowser.vdf");
        File.WriteAllText(file, Vdf);

        var added = new FavoriteManager().AddServers(file, new[] { S("Bad", "evil\"; x"), S("Ok", "5.6.7.8:27015") });

        Assert.Equal(1, added);
    }

    [Fact]
    public void EscapesQuotesAndBackslashesInNames()
    {
        using var dir = new TempDir();
        var file = dir.Combine("ServerBrowser.vdf");
        File.WriteAllText(file, Vdf);

        new FavoriteManager().AddServers(file, new[] { S("Say \"hi\" \\o/", "9.9.9.9:27015") });

        Assert.Contains("Say \\\"hi\\\" \\\\o/", File.ReadAllText(file));
    }

    [Fact]
    public void PendingAdditionsDoesNotWrite()
    {
        using var dir = new TempDir();
        var file = dir.Combine("ServerBrowser.vdf");
        File.WriteAllText(file, Vdf);

        var pending = new FavoriteManager().PendingAdditions(file, new[] { S("A", "2.2.2.2:27015") });

        Assert.Single(pending);
        Assert.Equal(Vdf, File.ReadAllText(file));
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }
        return count;
    }
}
