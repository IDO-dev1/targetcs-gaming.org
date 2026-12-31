using System.Diagnostics;
using TargetCS_Gaming.org.Helpers;

namespace TargetCS_Gaming.org.Services;

public class FastDlService
{
    public async Task<bool> IsReachableAsync(string baseUrl, CancellationToken cancellationToken = default)
    {
        if (!UrlSafety.TryGetWebUrl(baseUrl, requireHttps: true, out var uri))
            return false;

        try
        {
            using var cts = AppHttp.CreateTimeout(TimeSpan.FromSeconds(10), cancellationToken);
            using var response = await AppHttp.Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cts.Token);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            return false;
        }
    }

    public void OpenInBrowser(string url)
    {
        if (!UrlSafety.TryGetWebUrl(url, requireHttps: true, out var uri))
            return;

        Process.Start(new ProcessStartInfo
        {
            FileName = uri.AbsoluteUri,
            UseShellExecute = true
        });
    }
}
