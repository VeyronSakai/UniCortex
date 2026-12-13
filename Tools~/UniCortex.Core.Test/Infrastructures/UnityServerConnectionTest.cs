using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using UniCortex.Core.Infrastructures;

namespace UniCortex.Core.Test.Infrastructures;

[TestFixture]
public class UnityServerConnectionTest
{
    [Test]
    public async ValueTask ConnectAsync_ConnectsToOpenPort()
    {
        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        // Act
        await using var stream =
            await UnityServerConnection.ConnectAsync(CreateEndPoint(port), UnityServerConnection.ConnectTimeout,
                CancellationToken.None);

        // Assert
        using var accepted = await listener.AcceptTcpClientAsync();
        Assert.That(accepted.Connected, Is.True);
    }

    [Test]
    public void ConnectAsync_FailsQuickly_WhenPortIsClosed()
    {
        // Arrange
        var port = GetFreePort();
        var stopwatch = Stopwatch.StartNew();

        // Act
        var exception = Assert.CatchAsync<SocketException>(async () =>
            await UnityServerConnection.ConnectAsync(CreateEndPoint(port), UnityServerConnection.ConnectTimeout,
                CancellationToken.None));

        // Assert
        // Windows resends the SYN by default, which takes about 2 seconds, or forever on some builds.
        Assert.That(exception!.SocketErrorCode, Is.EqualTo(SocketError.ConnectionRefused));
        Assert.That(stopwatch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(1.5)));
    }

    [Test]
    public void CreateTcpInitialRtoParameters_LaysOutTheStructOfWindows()
    {
        // Act
        var parameters = UnityServerConnection.CreateTcpInitialRtoParameters(0xFFFF, 0xFE);

        // Assert
        // The bytes that curl passes for TCP_INITIAL_RTO_UNSPECIFIED_RTT and TCP_INITIAL_RTO_NO_SYN_RETRANSMISSIONS.
        Assert.That(parameters, Is.EqualTo(new byte[] { 0xFF, 0xFF, 0xFE, 0x00 }));
    }

    [Test]
    public void ConnectAsync_FailsWithTimedOut_WhenConnectionHangs()
    {
        // Arrange
        // 192.0.2.1 is reserved for documentation (RFC 5737): nothing answers it, so the connection hangs.
        var endPoint = new DnsEndPoint("192.0.2.1", 80);

        // Act
        var exception = Assert.CatchAsync<SocketException>(async () =>
            await UnityServerConnection.ConnectAsync(endPoint, TimeSpan.FromMilliseconds(500),
                CancellationToken.None));

        // Assert
        if (exception!.SocketErrorCode is SocketError.NetworkUnreachable or SocketError.HostUnreachable)
        {
            Assert.Ignore("This machine has no route to 192.0.2.1, so the connection fails rather than hangs.");
        }

        Assert.That(exception.SocketErrorCode, Is.EqualTo(SocketError.TimedOut));
    }

    [Test]
    public void ConnectAsync_ThrowsOperationCanceledException_WhenCallerCancels()
    {
        // Arrange
        var port = GetFreePort();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        // Act & Assert
        Assert.CatchAsync<OperationCanceledException>(async () =>
            await UnityServerConnection.ConnectAsync(CreateEndPoint(port), UnityServerConnection.ConnectTimeout,
                cancellation.Token));
    }

    [Test]
    public async ValueTask SendAsync_ReachesServerThatOpensAfterRequestWasSent()
    {
        // Arrange
        // The port is closed when the request is sent, as during a domain reload, and opens a little later.
        var port = GetFreePort();
        using var client = new HttpClient(
            new HttpRequestHandler(NullLogger<HttpRequestHandler>.Instance)
            {
                InnerHandler = UnityServerConnection.CreateHandler()
            });
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        // Act
        var sending = client.GetAsync($"http://127.0.0.1:{port}/", cancellation.Token);
        await Task.Delay(TimeSpan.FromSeconds(1.5), cancellation.Token);
        using var listener = new TcpListener(IPAddress.Loopback, port);
        listener.Start();
        await AnswerOneRequestAsync(listener, cancellation.Token);
        using var response = await sending;

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    private static DnsEndPoint CreateEndPoint(int port)
    {
        return new DnsEndPoint("127.0.0.1", port);
    }

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static async Task AnswerOneRequestAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        using var accepted = await listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = accepted.GetStream();
        var buffer = new byte[4096];
        var request = new StringBuilder();
        while (!request.ToString().Contains("\r\n\r\n"))
        {
            var read = await stream.ReadAsync(buffer, cancellationToken);
            if (read == 0)
            {
                return;
            }

            request.Append(Encoding.ASCII.GetString(buffer, 0, read));
        }

        var response = Encoding.ASCII.GetBytes(
            "HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
        await stream.WriteAsync(response, cancellationToken);
    }
}
