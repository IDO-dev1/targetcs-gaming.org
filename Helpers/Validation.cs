using System.Globalization;
using System.Text.RegularExpressions;

namespace TargetCS_Gaming.org.Helpers;

/// <summary>Input checks for values that come from the remote manifest.</summary>
public static class Validation
{
    public const int DefaultServerPort = 27015;
    public const int MaxServerNameLength = 64;

    private static readonly Regex HostPattern = new(
        @"^[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)*$",
        RegexOptions.CultureInvariant);

    private static readonly Regex Sha256Pattern = new(
        @"^[A-Fa-f0-9]{64}$",
        RegexOptions.CultureInvariant);

    public static bool IsSha256(string? value) =>
        value is not null && Sha256Pattern.IsMatch(value.Trim());

    /// <summary>Accepts "host" or "host:port" where host is a hostname or IPv4 address.</summary>
    public static bool TryParseServerAddress(string? value, out string host, out int port)
    {
        host = string.Empty;
        port = 0;

        if (string.IsNullOrWhiteSpace(value))
            return false;

        var text = value.Trim();
        var colon = text.LastIndexOf(':');
        var hostPart = colon < 0 ? text : text[..colon];
        var portPart = colon < 0
            ? DefaultServerPort.ToString(CultureInfo.InvariantCulture)
            : text[(colon + 1)..];

        if (hostPart.Length == 0 || hostPart.Length > 253 || !HostPattern.IsMatch(hostPart))
            return false;

        if (!int.TryParse(portPart, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedPort)
            || parsedPort < 1 || parsedPort > 65535)
            return false;

        host = hostPart;
        port = parsedPort;
        return true;
    }

    public static string NormalizeAddress(string host, int port) =>
        $"{host.ToLowerInvariant()}:{port.ToString(CultureInfo.InvariantCulture)}";

    /// <summary>Removes control characters (which could break the .vdf file) and limits length.</summary>
    public static string SanitizeServerName(string? name, string fallback)
    {
        var cleaned = new string((name ?? string.Empty).Where(c => !char.IsControl(c)).ToArray()).Trim();

        if (cleaned.Length > MaxServerNameLength)
            cleaned = cleaned[..MaxServerNameLength].TrimEnd();

        return cleaned.Length == 0 ? fallback : cleaned;
    }
}
