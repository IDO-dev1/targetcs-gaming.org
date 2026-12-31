namespace TargetCS_Gaming.org.Services;

/// <summary>One shared HttpClient for the whole app. Timeouts are applied per request.</summary>
public static class AppHttp
{
    public static HttpClient Client { get; } = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"TargetCS-Gaming.org/{AppInfo.VersionString}");
        return client;
    }

    public static CancellationTokenSource CreateTimeout(TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(timeout);
        return cts;
    }

    /// <summary>Reads a response body, refusing anything larger than maxBytes.</summary>
    public static async Task<byte[]> ReadCappedAsync(HttpContent content, long maxBytes, CancellationToken cancellationToken)
    {
        if (content.Headers.ContentLength is long declared && declared > maxBytes)
            throw new InvalidDataException("The server response is larger than allowed.");

        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;

        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > maxBytes)
                throw new InvalidDataException("The server response is larger than allowed.");

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}
