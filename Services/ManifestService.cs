using System.Text.Json;
using TargetCS_Gaming.org.Helpers;
using TargetCS_Gaming.org.Models;

namespace TargetCS_Gaming.org.Services;

public class ManifestService
{
    private const long MaxManifestBytes = 1024 * 1024;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<UpdateManifest> DownloadAsync(string url, CancellationToken cancellationToken = default)
    {
        if (!UrlSafety.TryGetWebUrl(url, requireHttps: true, out var uri))
            throw new InvalidDataException("The manifest URL must be HTTPS.");

        using var cts = AppHttp.CreateTimeout(TimeSpan.FromSeconds(30), cancellationToken);
        using var response = await AppHttp.Client.GetAsync(uri, cts.Token);
        response.EnsureSuccessStatusCode();

        var bytes = await AppHttp.ReadCappedAsync(response.Content, MaxManifestBytes, cts.Token);

        var manifest = JsonSerializer.Deserialize<UpdateManifest>(bytes, Options)
            ?? throw new InvalidDataException("The update manifest is empty.");

        foreach (var warning in ManifestValidator.Sanitize(manifest))
            AppLog.Warn($"Manifest: {warning}");

        return manifest;
    }
}
