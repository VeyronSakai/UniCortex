using System.Buffers.Binary;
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

    // The names and values of mstcpip.h in the Windows SDK, which .NET does not define (neither IOControlCode nor
    // SocketOptionName has them). curl, libuv and Chromium set the same values.
    private const int SioTcpInitialRto = unchecked((int)0x98000011);
    private const ushort TcpInitialRtoUnspecifiedRtt = ushort.MaxValue;
    private const byte TcpInitialRtoNoSynRetransmissions = 0xFE;

    private static readonly byte[] s_noSynRetransmissions =
        CreateTcpInitialRtoParameters(TcpInitialRtoUnspecifiedRtt, TcpInitialRtoNoSynRetransmissions);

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
    /// SYN is not resent after the port answers with RST. Windows resends it by default, which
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
            // Every connection goes to the Editor's server, which UnityServerUrlProvider limits to 127.0.0.1.
            if (OperatingSystem.IsWindows())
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

    /// <summary>
    /// The bytes of TCP_INITIAL_RTO_PARAMETERS, the input of SIO_TCP_INITIAL_RTO: USHORT Rtt, UCHAR
    /// MaxSynRetransmissions, then one byte of padding, in the byte order of Windows (little-endian).
    /// </summary>
    internal static byte[] CreateTcpInitialRtoParameters(ushort rtt, byte maxSynRetransmissions)
    {
        var parameters = new byte[4];
        BinaryPrimitives.WriteUInt16LittleEndian(parameters, rtt);
        parameters[2] = maxSynRetransmissions;
        return parameters;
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
