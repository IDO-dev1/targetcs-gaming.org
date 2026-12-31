using System.Diagnostics;
using System.Text;
using TargetCS_Gaming.org.Helpers;

namespace TargetCS_Gaming.org.Services;

public class SelfUpdateService
{
    public const long MaxDownloadBytes = 200L * 1024 * 1024;

    private const string DefaultExeName = "TargetCS-Gaming.org.exe";

    /// <summary>True only when the manifest version is newer. Downgrades and bad version strings are ignored.</summary>
    public static bool IsNewVersionAvailable(string currentVersion, string latestVersion)
    {
        var latest = ParseVersion(latestVersion);
        if (latest == null)
            return false;

        var current = ParseVersion(currentVersion);
        return current == null || latest > current;
    }

    private static Version? ParseVersion(string? text)
    {
        var trimmed = text?.Trim().TrimStart('v', 'V');
        return Version.TryParse(trimmed, out var version) ? version : null;
    }

    /// <summary>Downloads the new executable and checks its SHA-256 before it is accepted.</summary>
    public async Task<string> DownloadUpdateAsync(string url, string expectedSha256, CancellationToken cancellationToken = default)
    {
        if (!UrlSafety.TryGetWebUrl(url, requireHttps: true, out var uri))
            throw new InvalidDataException("The update link must be HTTPS.");

        if (!Validation.IsSha256(expectedSha256))
            throw new InvalidDataException("The update has no valid SHA-256 checksum, so it was not downloaded.");

        Directory.CreateDirectory(AppPaths.SelfUpdateDirectory);

        var fileName = FileOps.SafeFileName(Path.GetFileName(uri.AbsolutePath), DefaultExeName);
        if (!fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            fileName = DefaultExeName;

        var destination = Path.Combine(AppPaths.SelfUpdateDirectory, $"{Guid.NewGuid():N}_{fileName}");

        try
        {
            using var cts = AppHttp.CreateTimeout(TimeSpan.FromMinutes(5), cancellationToken);
            using var response = await AppHttp.Client.GetAsync(uri, cts.Token);
            response.EnsureSuccessStatusCode();

            var bytes = await AppHttp.ReadCappedAsync(response.Content, MaxDownloadBytes, cts.Token);

            if (!LooksLikeWindowsExecutable(bytes))
                throw new InvalidDataException("The downloaded update is not a Windows program.");

            if (!Hashing.Matches(expectedSha256, Hashing.Sha256Of(bytes)))
                throw new InvalidDataException("The update checksum did not match, so the update was discarded.");

            await File.WriteAllBytesAsync(destination, bytes, cts.Token);
            return destination;
        }
        catch
        {
            FileOps.TryDelete(destination);
            throw;
        }
    }

    private static bool LooksLikeWindowsExecutable(byte[] bytes) =>
        bytes.Length > 64 && bytes[0] == (byte)'M' && bytes[1] == (byte)'Z';

    /// <summary>Starts the update script and exits. The script waits for this process to close first.</summary>
    public void LaunchUpdaterAndExit(string downloadedExe)
    {
        var currentExe = Environment.ProcessPath
            ?? throw new InvalidOperationException("The running program path is unknown.");

        Directory.CreateDirectory(AppPaths.SelfUpdateDirectory);
        Directory.CreateDirectory(AppPaths.LogsDirectory);

        var script = UpdateScriptBuilder.Build(
            Environment.ProcessId,
            Path.GetFullPath(downloadedExe),
            currentExe,
            Path.Combine(AppPaths.LogsDirectory, "update.log"));

        var scriptPath = Path.Combine(AppPaths.SelfUpdateDirectory, $"update-{Guid.NewGuid():N}.cmd");
        File.WriteAllText(scriptPath, script, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        AppLog.Info("Installing update and restarting.");

        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            ArgumentList = { "/c", scriptPath },
            CreateNoWindow = true,
            UseShellExecute = false
        });

        Environment.Exit(0);
    }
}
