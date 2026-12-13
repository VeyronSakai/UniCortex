using System.Net;
using System.Net.Sockets;

namespace UniCortex.Core.Infrastructures;

/// <summary>
/// Opens the TCP connections to the Editor's server, which listens on a loopback address. The server is closed while
/// the domain reloads, and HttpRequestHandler resends a request until it is open again, so a connection to the closed
/// port has to fail quickly rather than wait.
/// </summary>
internal static class UnityServerConnection
{
    /// <summary>
    /// A connection to a loopback address is made at once when the port is open, even while the Editor's main thread
    /// is busy: the system accepts it. This limit only matters when the connection hangs for another reason.
    /// </summary>
    internal static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(5);

    // SIO_TCP_INITIAL_RTO with TCP_INITIAL_RTO_UNSPECIFIED_RTT and TCP_INITIAL_RTO_NO_SYN_RETRANSMISSIONS, as curl,
    // libuv and Chromium set it.
    private const int SioTcpInitialRto = unchecked((int)0x98000011);
    private static readonly byte[] s_noSynRetransmissions = [0xFF, 0xFF, 0xFE, 0x00];

    /// <summary>
    /// The time limit is in the callback rather than in SocketsHttpHandler.ConnectTimeout: that one fails with
    /// TaskCanceledException, which HttpRequestHandler does not resend, while a SocketException from the callback
    /// reaches it as HttpRequestException.
    /// </summary>
    internal static SocketsHttpHandler CreateHandler()
    {
        return new SocketsHttpHandler
        {
            ConnectCallback = (context, cancellationToken) =>
                ConnectAsync(context.DnsEndPoint, ConnectTimeout, cancellationToken)
        };
    }

    /// <summary>
    /// The same as the default connection of SocketsHttpHandler, except for the time limit, and that on Windows the
    /// SYN to a loopback address is not resent after the port answers with RST. Windows resends it by default, which
    /// delays the refusal by about 2 seconds, and on some builds (seen on Windows 11 25H2, build 26200.9711) the
    /// connection never completes after that, not even when the port is open again. Resending only helps when a
    /// packet is lost on a network, which does not happen on loopback; HttpRequestHandler resends the request instead.
    /// </summary>
    /// <exception cref="SocketException">The connection was refused, or it was not made within the time limit
    /// (<see cref="SocketError.TimedOut"/>).</exception>
    internal static async ValueTask<Stream> ConnectAsync(DnsEndPoint endPoint, TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            if (OperatingSystem.IsWindows() && IsLoopback(endPoint))
            {
                DisableSynRetransmissions(socket);
            }

            using var timeoutCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCancellation.CancelAfter(timeout);
            try
            {
                await socket.ConnectAsync(endPoint, timeoutCancellation.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new SocketException((int)SocketError.TimedOut);
            }

            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    internal static bool IsLoopback(DnsEndPoint endPoint)
    {
        return string.Equals(endPoint.Host, "localhost", StringComparison.OrdinalIgnoreCase) ||
               (IPAddress.TryParse(endPoint.Host, out var address) && IPAddress.IsLoopback(address));
    }

    private static void DisableSynRetransmissions(Socket socket)
    {
        try
        {
            socket.IOControl(SioTcpInitialRto, s_noSynRetransmissions, null);
        }
        catch (SocketException)
        {
            // Versions of Windows before 10 1703 do not have the option, and they resend the SYN as before.
        }
    }
}
