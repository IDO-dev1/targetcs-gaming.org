using System.Text;
using TargetCS_Gaming.org.Services;
using Xunit;

namespace TargetCS_Gaming.org.Tests;

public class A2SInfoParserTests
{
    private static byte[] Cat(params byte[][] parts) => parts.SelectMany(p => p).ToArray();

    private static byte[] Str(string s) => Encoding.UTF8.GetBytes(s + "\0");

    private static readonly byte[] Header = { 0xFF, 0xFF, 0xFF, 0xFF };

    [Fact]
    public void ParsesSourceReply()
    {
        var packet = Cat(
            Header, new byte[] { 0x49, 0x11 },
            Str("My Server"), Str("de_dust2"), Str("cstrike"), Str("Counter-Strike"),
            new byte[] { 0x0A, 0x00, 5, 32, 0, (byte)'d', (byte)'l', 0, 0 });

        var status = A2SInfoParser.Parse(packet);

        Assert.NotNull(status);
        Assert.Equal("My Server", status!.Name);
        Assert.Equal("de_dust2", status.Map);
        Assert.Equal(5, status.Players);
        Assert.Equal(32, status.MaxPlayers);
    }

    [Fact]
    public void ParsesGoldSrcReply()
    {
        var packet = Cat(
            Header, new byte[] { 0x6D },
            Str("1.2.3.4:27015"), Str("Old Server"), Str("de_inferno"), Str("cstrike"), Str("Counter-Strike"),
            new byte[] { 7, 32, 48 });

        var status = A2SInfoParser.Parse(packet);

        Assert.NotNull(status);
        Assert.Equal("Old Server", status!.Name);
        Assert.Equal(7, status.Players);
        Assert.Equal(32, status.MaxPlayers);
    }

    [Fact]
    public void DetectsChallengeReply()
    {
        var packet = Cat(Header, new byte[] { 0x41, 0x78, 0x56, 0x34, 0x12 });

        Assert.True(A2SInfoParser.TryGetChallenge(packet, out var challenge));
        Assert.Equal(0x12345678, challenge);
    }

    [Fact]
    public void TruncatedReplyReturnsNull()
    {
        var packet = Cat(Header, new byte[] { 0x49, 0x11 }, Encoding.UTF8.GetBytes("no terminator"));

        Assert.Null(A2SInfoParser.Parse(packet));
    }

    [Fact]
    public void RequestStartsWithSourceQueryHeader()
    {
        var request = A2SInfoParser.BuildInfoRequest();

        Assert.Equal(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0x54 }, request.Take(5).ToArray());
        Assert.Contains("Source Engine Query", Encoding.ASCII.GetString(request));
    }
}
