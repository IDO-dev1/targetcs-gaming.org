using System.Diagnostics.CodeAnalysis;

namespace TargetCS_Gaming.org.Helpers;

public static class UrlSafety
{
    /// <summary>Accepts absolute http(s) URLs without embedded credentials.</summary>
    public static bool TryGetWebUrl(string? url, bool requireHttps, [NotNullWhen(true)] out Uri? uri)
    {
        uri = null;

        if (string.IsNullOrWhiteSpace(url))
            return false;

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var parsed))
            return false;

        var schemeOk = parsed.Scheme == Uri.UriSchemeHttps
            || (!requireHttps && parsed.Scheme == Uri.UriSchemeHttp);

        if (!schemeOk || string.IsNullOrEmpty(parsed.Host) || !string.IsNullOrEmpty(parsed.UserInfo))
            return false;

        uri = parsed;
        return true;
    }
}
