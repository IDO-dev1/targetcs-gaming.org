using System.Buffers.Binary;
using System.Text;

namespace TargetCS_Gaming.org.Services;

public sealed record ServerStatus(string Name, string Map, int Players, int MaxPlayers);

/// <summary>Parses Source / GoldSrc A2S_INFO replies. Pure functions, so they can be tested without a network.</summary>
public static class A2SInfoParser
{
    private const byte SourceInfoType = 0x49;   // 'I'
    private const byte GoldSrcInfoType = 0x6D;  // 'm'
    private const byte ChallengeType = 0x41;    // 'A'

    public static byte[] BuildInfoRequest(int? challenge = null)
    {
        var payload = Encoding.ASCII.GetBytes("Source Engine Query\0");
        var request = new List<byte> { 0xFF, 0xFF, 0xFF, 0xFF, 0x54 };
        request.AddRange(payload);

        if (challenge is int value)
        {
            var bytes = new byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
            request.AddRange(bytes);
        }

        return request.ToArray();
    }

    public static bool TryGetChallenge(byte[] data, out int challenge)
    {
        challenge = 0;
        if (data.Length < 9 || !HasHeader(data) || data[4] != ChallengeType)
            return false;

        challenge = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(5, 4));
        return true;
    }

    public static ServerStatus? Parse(byte[] data)
    {
        if (data.Length < 6 || !HasHeader(data))
            return null;

        try
        {
            var type = data[4];
            var pos = 5;

            if (type == SourceInfoType)
            {
                pos += 1; // protocol version
                var name = ReadString(data, ref pos);
                var map = ReadString(data, ref pos);
                _ = ReadString(data, ref pos); // folder
                _ = ReadString(data, ref pos); // game
                pos += 2;                      // app id
                var players = data[pos++];
                var maxPlayers = data[pos++];
                return new ServerStatus(name, map, players, maxPlayers);
            }

            if (type == GoldSrcInfoType)
            {
                _ = ReadString(data, ref pos); // address
                var name = ReadString(data, ref pos);
                var map = ReadString(data, ref pos);
                _ = ReadString(data, ref pos); // folder
                _ = ReadString(data, ref pos); // game
                var players = data[pos++];
                var maxPlayers = data[pos++];
                return new ServerStatus(name, map, players, maxPlayers);
            }

            return null;
        }
        catch (IndexOutOfRangeException)
        {
            return null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    private static bool HasHeader(byte[] data) =>
        data[0] == 0xFF && data[1] == 0xFF && data[2] == 0xFF && data[3] == 0xFF;

    private static string ReadString(byte[] data, ref int pos)
    {
        var end = Array.IndexOf(data, (byte)0, pos);
        if (end < 0)
            throw new InvalidDataException("Unterminated string in server reply.");

        var text = Encoding.UTF8.GetString(data, pos, end - pos);
        pos = end + 1;
        return text;
    }
}
