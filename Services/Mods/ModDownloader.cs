using TargetCS_Gaming.org.Helpers;

namespace TargetCS_Gaming.org.Services.Mods;

/// <summary>Streams a mod archive to disk and keeps it only if its SHA-256 matches the catalog.</summary>
public static class ModDownloader
{
    public const long MaxArchiveBytes = 300L * 1024 * 1024;

    public static async Task DownloadVerifiedAsync(string url, string expectedSha256, string destination, CancellationToken cancellationToken = default)
    {
        if (!UrlSafety.TryGetWebUrl(url, requireHttps: true, out var uri))
            throw new InvalidDataException("Mod archives must be served over HTTPS.");

        if (!Validation.IsSha256(expectedSha256))
            throw new InvalidDataException("The mod has no valid checksum.");

        var directory = Path.GetDirectoryName(destination);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var partial = destination + ".part";

        try
        {
            using var cts = AppHttp.CreateTimeout(TimeSpan.FromMinutes(15), cancellationToken);
            using var response = await AppHttp.Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cts.Token);
            response.EnsureSuccessStatusCode();

            if (response.Content.Headers.ContentLength is long declared && declared > MaxArchiveBytes)
                throw new InvalidDataException("The mod archive is larger than allowed.");

            using var network = await response.Content.ReadAsStreamAsync(cts.Token);
            using (var output = File.Create(partial))
            {
                var buffer = new byte[81920];
                long total = 0;
                int read;
                while ((read = await network.ReadAsync(buffer, cts.Token)) > 0)
                {
                    total += read;
                    if (total > MaxArchiveBytes)
                        throw new InvalidDataException("The mod archive is larger than allowed.");

                    await output.WriteAsync(buffer.AsMemory(0, read), cts.Token);
                }
            }

            if (!Hashing.Matches(expectedSha256, Hashing.Sha256OfFile(partial)))
                throw new InvalidDataException("The mod archive checksum did not match, so it was discarded.");

            File.Move(partial, destination, overwrite: true);
        }
        catch
        {
            FileOps.TryDelete(partial);
            throw;
        }
    }
}
