using System.Net;
using System.Net.Sockets;

namespace UniCortex.Core.Infrastructures;

/// <summary>
/// Opens the TCP connections to the Editor's server, which listens on a loopback address. The server is closed while
/// the domain reloads, and HttpRequestHandler resends a request until it is open again, so a connection to the closed
/// port has to fail rather than wait.
/// </summary>
internal static class UnityServerConnection
{
    /// <summary>
    /// A connection to a loopback address is made at once when the port is open, even while the Editor's main thread
    /// is busy: the system accepts it. A connection that is not made within this limit fails, and the request is
    /// resent; it was not sent yet, so resending it is safe. Windows resends the SYN after the closed port answers
    /// with RST, which delays the refusal by about 2 seconds, and on some builds (seen on Windows 11 25H2, build
    /// 26200.9711) the connection never completes after that, not even when the port is open again.
    /// </summary>
    internal static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(1);

    /// <summary>
    /// The time limit is in the callback rather than in SocketsHttpHandler.ConnectTimeout: that one fails with
    /// TaskCanceledException, which HttpRequestHandler does not resend, while a SocketException from the callback
    /// reaches it as HttpRequestException.
    /// Redirects are not followed: the Editor never sends one, and following one would change the request's address,
    /// method and body in place. A process that holds the Editor's old port while the domain reloads could then make
    /// UnityServerConfigHandler sign a request of its choosing with the next token. A 3xx is not signed, so it is
    /// resent like any other response that did not come from the Editor.
    /// </summary>
    internal static SocketsHttpHandler CreateHandler()
    {
        return new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            ConnectCallback = (context, cancellationToken) =>
                ConnectAsync(context.DnsEndPoint, ConnectTimeout, cancellationToken)
        };
    }

    /// <summary>
    /// The same as the default connection of SocketsHttpHandler, except for the time limit.
    /// </summary>
    /// <exception cref="SocketException">The connection was refused, or it was not made within the time limit
    /// (<see cref="SocketError.TimedOut"/>).</exception>
    internal static async ValueTask<Stream> ConnectAsync(DnsEndPoint endPoint, TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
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
}
