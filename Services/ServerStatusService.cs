using System.Net.Sockets;
using TargetCS_Gaming.org.Helpers;

namespace TargetCS_Gaming.org.Services;

public static class ServerStatusService
{
    /// <summary>Returns null when the server does not answer in time (treated as offline).</summary>
    public static async Task<ServerStatus?> QueryAsync(string host, int port, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        try
        {
            using var udp = new UdpClient();
            udp.Connect(host, port);

            using var cts = AppHttp.CreateTimeout(timeout, cancellationToken);

            await udp.SendAsync(A2SInfoParser.BuildInfoRequest().AsMemory(), cts.Token);
            var reply = (await udp.ReceiveAsync(cts.Token)).Buffer;

            if (A2SInfoParser.TryGetChallenge(reply, out var challenge))
            {
                await udp.SendAsync(A2SInfoParser.BuildInfoRequest(challenge).AsMemory(), cts.Token);
                reply = (await udp.ReceiveAsync(cts.Token)).Buffer;
            }

            return A2SInfoParser.Parse(reply);
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException or ObjectDisposedException)
        {
            return null;
        }
    }
}
