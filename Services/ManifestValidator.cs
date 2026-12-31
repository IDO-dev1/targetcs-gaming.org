using TargetCS_Gaming.org.Helpers;
using TargetCS_Gaming.org.Models;

namespace TargetCS_Gaming.org.Services;

/// <summary>
/// Treats the remote manifest as untrusted input: drops or disables anything unsafe and reports why.
/// </summary>
public static class ManifestValidator
{
    public const int MaxServers = 500;
    public const int MaxVersionLength = 32;

    public static IReadOnlyList<string> Sanitize(UpdateManifest manifest)
    {
        var warnings = new List<string>();

        var version = manifest.Version?.Trim() ?? string.Empty;
        if (version.Length == 0 || version.Length > MaxVersionLength)
            throw new InvalidDataException("The update manifest has no valid version.");
        manifest.Version = version;

        manifest.Cs16 ??= new GameUpdate();
        manifest.Czero ??= new GameUpdate();
        manifest.Theme ??= new ThemeManifest();
        manifest.FastDl ??= new FastDlManifest();
        manifest.Startup ??= new StartupOptions();
        manifest.SelfUpdate ??= new SelfUpdateManifest();

        SanitizeGame(manifest.Cs16, "CS 1.6", warnings);
        SanitizeGame(manifest.Czero, "Condition Zero", warnings);
        manifest.Servers = SanitizeServers(manifest.Servers, warnings);

        var theme = manifest.Theme;
        if (!string.IsNullOrEmpty(theme.BackgroundUrl) && !UrlSafety.TryGetWebUrl(theme.BackgroundUrl, true, out _))
        {
            warnings.Add("Theme background must be an HTTPS link; it was ignored.");
            theme.BackgroundUrl = "";
        }

        var fastDl = manifest.FastDl;
        if (fastDl.Enabled && !UrlSafety.TryGetWebUrl(fastDl.BaseUrl, true, out _))
        {
            warnings.Add("FastDL link must be HTTPS; FastDL was disabled.");
            fastDl.Enabled = false;
        }

        var selfUpdate = manifest.SelfUpdate;
        if (selfUpdate.Enabled &&
            (!UrlSafety.TryGetWebUrl(selfUpdate.DownloadUrl, true, out _) || !Validation.IsSha256(selfUpdate.Sha256)))
        {
            warnings.Add("App self-update was disabled: it needs an HTTPS download link and a SHA-256 checksum.");
            selfUpdate.Enabled = false;
        }

        return warnings;
    }

    private static void SanitizeGame(GameUpdate game, string gameName, List<string> warnings)
    {
        if (!string.IsNullOrEmpty(game.GameMenuUrl) && !UrlSafety.TryGetWebUrl(game.GameMenuUrl, true, out _))
        {
            warnings.Add($"{gameName} menu link must be HTTPS; it was ignored.");
            game.GameMenuUrl = "";
        }
    }

    public static List<ServerEntry> SanitizeServers(IEnumerable<ServerEntry>? servers, List<string> warnings)
    {
        var result = new List<ServerEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var server in servers ?? Enumerable.Empty<ServerEntry>())
        {
            if (result.Count >= MaxServers)
            {
                warnings.Add($"Only the first {MaxServers} servers are used.");
                break;
            }

            if (!Validation.TryParseServerAddress(server?.Address, out var host, out var port))
            {
                warnings.Add($"Skipped invalid server address '{server?.Address}'.");
                continue;
            }

            var key = Validation.NormalizeAddress(host, port);
            if (!seen.Add(key))
                continue;

            result.Add(new ServerEntry
            {
                Name = Validation.SanitizeServerName(server!.Name, key),
                Address = key
            });
        }

        return result;
    }
}
