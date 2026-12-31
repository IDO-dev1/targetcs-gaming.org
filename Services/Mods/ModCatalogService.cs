using System.Text.Json;
using System.Text.RegularExpressions;
using TargetCS_Gaming.org.Helpers;
using TargetCS_Gaming.org.Models;

namespace TargetCS_Gaming.org.Services.Mods;

public class ModCatalogService
{
    private const long MaxCatalogBytes = 2 * 1024 * 1024;
    private static readonly Regex IdPattern = new("^[a-z0-9][a-z0-9-]{1,39}$", RegexOptions.CultureInvariant);

    public async Task<IReadOnlyList<ModEntry>> DownloadAsync(string url, CancellationToken cancellationToken = default)
    {
        if (!UrlSafety.TryGetWebUrl(url, requireHttps: true, out var uri))
            throw new InvalidDataException("The mod catalog must be served over HTTPS.");

        using var cts = AppHttp.CreateTimeout(TimeSpan.FromSeconds(30), cancellationToken);
        using var response = await AppHttp.Client.GetAsync(uri, cts.Token);
        response.EnsureSuccessStatusCode();

        var bytes = await AppHttp.ReadCappedAsync(response.Content, MaxCatalogBytes, cts.Token);
        var catalog = JsonSerializer.Deserialize<ModCatalog>(bytes, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("The mod catalog is empty.");

        return Sanitize(catalog);
    }

    /// <summary>Keeps only entries that pass every rule. Each dropped entry is logged with its reason.</summary>
    public static List<ModEntry> Sanitize(ModCatalog catalog)
    {
        var result = new List<ModEntry>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var mod in catalog.Mods ?? new List<ModEntry>())
        {
            var problem = Check(mod);
            if (problem != null)
            {
                AppLog.Warn($"Mod catalog: skipped '{mod?.Id}': {problem}");
                continue;
            }

            if (!ids.Add(mod!.Id))
            {
                AppLog.Warn($"Mod catalog: skipped duplicate id '{mod.Id}'.");
                continue;
            }

            mod.Conflicts ??= new List<string>();
            result.Add(mod);
        }

        return result;
    }

    private static string? Check(ModEntry? mod)
    {
        if (mod == null) return "empty entry";
        if (!IdPattern.IsMatch(mod.Id ?? "")) return "id must be 2-40 lowercase letters, digits or hyphens";
        if (string.IsNullOrWhiteSpace(mod.Name) || mod.Name.Length > 80) return "name is missing or too long";
        if (string.IsNullOrWhiteSpace(mod.Version) || mod.Version.Length > 32) return "version is missing or too long";
        if (!UrlSafety.TryGetWebUrl(mod.ArchiveUrl, requireHttps: true, out _)) return "archive link must be HTTPS";
        if (!Validation.IsSha256(mod.ArchiveSha256)) return "archive checksum is missing or invalid";
        if (mod.ArchiveFormat is not ("tar" or "tar.gz")) return "archive format must be tar or tar.gz";
        if (!ModPolicy.GameFolders.Contains(mod.GameFolder, StringComparer.OrdinalIgnoreCase)) return "game folder is not allowed";
        return null;
    }
}
