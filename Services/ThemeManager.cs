using System.Drawing;
using TargetCS_Gaming.org.Helpers;
using TargetCS_Gaming.org.Models;

namespace TargetCS_Gaming.org.Services;

public class ThemeManager
{
    private const long MaxBackgroundBytes = 10 * 1024 * 1024;

    public async Task<Image?> GetThemeBackgroundAsync(ThemeManifest theme, CancellationToken cancellationToken = default)
    {
        if (theme == null || !UrlSafety.TryGetWebUrl(theme.BackgroundUrl, requireHttps: true, out _))
            return null;

        Directory.CreateDirectory(AppPaths.ThemesDirectory);
        var cacheFile = Path.Combine(AppPaths.ThemesDirectory, ThemeCache.FileNameFor(theme.Name, theme.BackgroundUrl));

        if (File.Exists(cacheFile))
        {
            try
            {
                return LoadImage(File.ReadAllBytes(cacheFile));
            }
            catch (Exception ex) when (ex is ArgumentException or OutOfMemoryException or IOException)
            {
                AppLog.Warn($"Cached theme image was unreadable: {ex.Message}");
                FileOps.TryDelete(cacheFile);
            }
        }

        try
        {
            using var cts = AppHttp.CreateTimeout(TimeSpan.FromSeconds(30), cancellationToken);
            using var response = await AppHttp.Client.GetAsync(theme.BackgroundUrl, cts.Token);
            response.EnsureSuccessStatusCode();

            var bytes = await AppHttp.ReadCappedAsync(response.Content, MaxBackgroundBytes, cts.Token);

            // Validate the image before it is cached.
            var image = LoadImage(bytes);
            await File.WriteAllBytesAsync(cacheFile, bytes, cts.Token);
            return image;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            AppLog.Warn($"Theme background could not be loaded: {ex.Message}");
            return null;
        }
    }

    /// <summary>Copies the decoded image so the source stream can be released.</summary>
    private static Image LoadImage(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var decoded = Image.FromStream(stream);
        return new Bitmap(decoded);
    }

    public Color ParseAccentColor(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Color.White;

        try
        {
            return ColorTranslator.FromHtml(value);
        }
        catch (ArgumentException)
        {
            return Color.White;
        }
    }
}
