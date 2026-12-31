using System.Security.Cryptography;

namespace TargetCS_Gaming.org.Helpers;

public static class Hashing
{
    public static string Sha256Of(Stream stream) =>
        Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();

    public static string Sha256Of(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    public static string Sha256OfFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Sha256Of(stream);
    }

    public static bool Matches(string expectedHex, string actualHex) =>
        string.Equals(expectedHex.Trim(), actualHex.Trim(), StringComparison.OrdinalIgnoreCase);
}
