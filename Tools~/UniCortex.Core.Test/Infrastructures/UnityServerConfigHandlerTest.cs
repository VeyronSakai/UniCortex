using System.Net;
using System.Text;
using NUnit.Framework;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.Infrastructures;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Test.Infrastructures;

[TestFixture]
public class UnityServerConfigHandlerTest
{
    private const string OldUrl = "http://127.0.0.1:50001";
    private const string NewUrl = "http://127.0.0.1:50002";
    private const string OldToken = "old-token";
    private const string NewToken = "new-token";

    [Test]
    public async ValueTask SendAsync_SignsRequestWithoutSendingToken()
    {
        // Arrange
        var server = new FakeServer();
        using var client = CreateClient(new FakeConfigProvider(OldUrl, OldToken), server);

        // Act
        using var response = await client.PostAsync($"{OldUrl}/menu-item/execute",
            new StringContent("{\"menuPath\":\"x\"}", Encoding.UTF8, "application/json"));

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(server.SignedWith, Is.EqualTo(new[] { OldToken }));
        Assert.That(server.RawHeaders.Single(), Does.Not.Contain(OldToken));
    }

    [Test]
    public async ValueTask SendAsync_SendsHashOfBody_SoThatServerCanCheckSignatureBeforeReadingBody()
    {
        // Arrange
        const string body = "{\"menuPath\":\"x\"}";
        var server = new FakeServer();
        using var client = CreateClient(new FakeConfigProvider(OldUrl, OldToken), server);

        // Act
        using var response = await client.PostAsync($"{OldUrl}/menu-item/execute",
            new StringContent(body, Encoding.UTF8, "application/json"));

        // Assert
        Assert.That(server.BodyHashes,
            Is.EqualTo(new[] { UniCortexSignature.HashBody(Encoding.UTF8.GetBytes(body)) }));
    }

    [Test]
    public async ValueTask SendAsync_SendsNewNonce_WhenRequestIsResent()
    {
        // Arrange
        var server = new FakeServer();
        using var invoker = CreateInvoker(new FakeConfigProvider(OldUrl, OldToken), server);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{OldUrl}/ping");
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();

        // Act
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();

        // Assert
        Assert.That(server.Nonces, Has.Count.EqualTo(2));
        Assert.That(server.Nonces[0], Is.Not.EqualTo(server.Nonces[1]));
    }

    [Test]
    public async ValueTask SendAsync_SignsWithCurrentToken_WhenRequestIsResent()
    {
        // Arrange
        // HttpRequestHandler resends the same request after a domain reload, which gives the server a new token.
        var configProvider = new FakeConfigProvider(OldUrl, OldToken);
        var server = new FakeServer();
        using var invoker = CreateInvoker(configProvider, server);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{OldUrl}/ping");
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();
        configProvider.Token = NewToken;
        server.Token = NewToken;

        // Act
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();

        // Assert
        Assert.That(server.SignedWith, Is.EqualTo(new[] { OldToken, NewToken }));
    }

    [Test]
    public async ValueTask SendAsync_SendsToCurrentAddress_WhenServerMovedToAnotherPort()
    {
        // Arrange
        // The domain reloaded, and the server started on a new port: the new token is valid only there, and another
        // process may listen on the old one.
        var configProvider = new FakeConfigProvider(OldUrl, OldToken);
        var server = new FakeServer();
        using var invoker = CreateInvoker(configProvider, server);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{OldUrl}/editor/status?verbose=true");
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();
        configProvider.Url = NewUrl;
        configProvider.Token = NewToken;
        server.Token = NewToken;

        // Act
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();

        // Assert
        Assert.That(server.Uris,
            Is.EqualTo(new[] { $"{OldUrl}/editor/status?verbose=true", $"{NewUrl}/editor/status?verbose=true" }));
        Assert.That(server.SignedWith, Is.EqualTo(new[] { OldToken, NewToken }));
    }

    [Test]
    public void SendAsync_SendsUnsignedRequestToOldAddress_WhenConfigFileIsGone()
    {
        // Arrange
        // The Editor quit and deleted the file, and another process may listen on its port.
        var configProvider = new FakeConfigProvider(OldUrl, OldToken) { Exists = false };
        var server = new FakeServer();
        using var invoker = CreateInvoker(configProvider, server);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{OldUrl}/ping");

        // Act & Assert
        Assert.ThrowsAsync<HttpRequestException>(() => invoker.SendAsync(request, CancellationToken.None));
        Assert.That(server.Uris, Is.EqualTo(new[] { $"{OldUrl}/ping" }));
        Assert.That(server.SignedWith, Is.EqualTo(new string?[] { null }));
    }

    [Test]
    public void SendAsync_SendsUnsignedRequest_WhenServerUrlIsNotLoopback()
    {
        // Arrange
        var server = new FakeServer();
        using var invoker = CreateInvoker(new FakeConfigProvider("http://192.168.0.10:50001", OldToken), server);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{OldUrl}/ping");

        // Act & Assert
        Assert.ThrowsAsync<HttpRequestException>(() => invoker.SendAsync(request, CancellationToken.None));
        Assert.That(server.Uris, Is.EqualTo(new[] { $"{OldUrl}/ping" }));
        Assert.That(server.SignedWith, Is.EqualTo(new string?[] { null }));
    }

    [Test]
    public void SendAsync_Throws_WhenResponseIsNotSigned()
    {
        // Arrange
        // Another process holds the port and answers in the Editor's place.
        var server = new FakeServer { SignResponses = false };
        using var invoker = CreateInvoker(new FakeConfigProvider(OldUrl, OldToken), server);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{OldUrl}/ping");

        // Act & Assert
        Assert.ThrowsAsync<HttpRequestException>(() => invoker.SendAsync(request, CancellationToken.None));
    }

    [Test]
    public void SendAsync_Throws_WhenResponseIsSignedWithAnotherToken()
    {
        // Arrange
        var server = new FakeServer { ResponseToken = "other-token" };
        using var invoker = CreateInvoker(new FakeConfigProvider(OldUrl, OldToken), server);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{OldUrl}/ping");

        // Act & Assert
        Assert.ThrowsAsync<HttpRequestException>(() => invoker.SendAsync(request, CancellationToken.None));
    }

    [Test]
    public void SendAsync_Throws_WhenResponseBodyWasChanged()
    {
        // Arrange
        var server = new FakeServer { ChangeBodyAfterSigning = true };
        using var invoker = CreateInvoker(new FakeConfigProvider(OldUrl, OldToken), server);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{OldUrl}/ping");

        // Act & Assert
        Assert.ThrowsAsync<HttpRequestException>(() => invoker.SendAsync(request, CancellationToken.None));
    }

    [Test]
    public async ValueTask SendAsync_PassesSignedResponseWithReadableBody()
    {
        // Arrange
        var server = new FakeServer();
        using var client = CreateClient(new FakeConfigProvider(OldUrl, OldToken), server);

        // Act
        using var response = await client.GetAsync($"{OldUrl}/ping");

        // Assert
        Assert.That(await response.Content.ReadAsStringAsync(), Is.EqualTo(FakeServer.ResponseBody));
    }

    [Test]
    public async ValueTask SendAsync_ReplacesBodyOfUnsignedUnauthorizedResponse()
    {
        // Arrange
        // The Editor's server does not sign a 401, so its body may come from whatever holds the port.
        var server = new FakeServer { Respond = _ => HttpStatusCode.Unauthorized, SignResponses = false };
        using var client = CreateClient(new FakeConfigProvider(OldUrl, OldToken), server);

        // Act
        using var response = await client.GetAsync($"{OldUrl}/ping");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(body, Does.Not.Contain(FakeServer.ResponseBody));
        Assert.That(body, Does.Contain("did not accept the request"));
    }

    [Test]
    public async ValueTask SendAsync_ResendsWithNewToken_WhenUnauthorizedAndTokenChanged()
    {
        // Arrange
        // The request read the token just before the Editor replaced it.
        var configProvider = new FakeConfigProvider(OldUrl, OldToken);
        var server = new FakeServer { Token = NewToken };
        server.Respond = signedWith =>
        {
            configProvider.Token = NewToken;
            return signedWith == NewToken ? HttpStatusCode.OK : HttpStatusCode.Unauthorized;
        };
        using var client = CreateClient(configProvider, server);

        // Act
        using var response = await client.GetAsync($"{OldUrl}/ping");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(server.SignedWith, Is.EqualTo(new[] { OldToken, NewToken }));
    }

    [Test]
    public async ValueTask SendAsync_ResendsToNewAddress_WhenUnauthorizedAndServerMoved()
    {
        // Arrange
        var configProvider = new FakeConfigProvider(OldUrl, OldToken);
        var server = new FakeServer { Token = NewToken };
        server.Respond = signedWith =>
        {
            configProvider.Url = NewUrl;
            configProvider.Token = NewToken;
            return signedWith == NewToken ? HttpStatusCode.OK : HttpStatusCode.Unauthorized;
        };
        using var client = CreateClient(configProvider, server);

        // Act
        using var response = await client.GetAsync($"{OldUrl}/ping");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(server.Uris, Is.EqualTo(new[] { $"{OldUrl}/ping", $"{NewUrl}/ping" }));
        Assert.That(server.SignedWith, Is.EqualTo(new[] { OldToken, NewToken }));
    }

    [Test]
    public async ValueTask SendAsync_ReturnsUnauthorized_WhenConfigDidNotChange()
    {
        // Arrange
        var server = new FakeServer { Respond = _ => HttpStatusCode.Unauthorized, SignResponses = false };
        using var client = CreateClient(new FakeConfigProvider(OldUrl, OldToken), server);

        // Act
        using var response = await client.GetAsync($"{OldUrl}/ping");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(server.SignedWith, Is.EqualTo(new[] { OldToken }));
    }

    [Test]
    public async ValueTask SendAsync_Throws_WhenServerMovesWhileAttemptGetsNoAnswer()
    {
        // Arrange
        // A process that holds the old port while the domain reloads accepts the request and never answers. Once the
        // Editor's new server writes the file, the attempt has to end, so that HttpRequestHandler resends it there.
        var configProvider = new FakeConfigProvider(OldUrl, OldToken);
        var server = new FakeServer { Delay = Timeout.InfiniteTimeSpan };
        using var invoker = CreateInvoker(configProvider, server);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{OldUrl}/ping");
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var sending = invoker.SendAsync(request, cancellation.Token);
        await Task.Delay(TimeSpan.FromMilliseconds(500), cancellation.Token);

        // Act
        configProvider.Url = NewUrl;
        configProvider.Token = NewToken;

        // Assert
        Assert.ThrowsAsync<HttpRequestException>(() => sending);
        Assert.That(cancellation.IsCancellationRequested, Is.False);
    }

    [Test]
    public async ValueTask SendAsync_WaitsForSlowAnswer_WhenServerDidNotMove()
    {
        // Arrange
        // The Editor may take long to run a request; the file still names the server that the attempt went to.
        var server = new FakeServer { Delay = TimeSpan.FromSeconds(1) };
        using var client = CreateClient(new FakeConfigProvider(OldUrl, OldToken), server);

        // Act
        using var response = await client.GetAsync($"{OldUrl}/ping");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    private static HttpClient CreateClient(IUnityServerConfigProvider configProvider, HttpMessageHandler inner)
    {
        return new HttpClient(new UnityServerConfigHandler(configProvider) { InnerHandler = inner });
    }

    // Sends the same request more than once, as HttpRequestHandler does; HttpClient refuses a request it has sent.
    private static HttpMessageInvoker CreateInvoker(IUnityServerConfigProvider configProvider,
        HttpMessageHandler inner)
    {
        return new HttpMessageInvoker(new UnityServerConfigHandler(configProvider) { InnerHandler = inner });
    }

    private sealed class FakeConfigProvider(string url, string? token) : IUnityServerConfigProvider
    {
        public string Url { get; set; } = url;

        public string? Token { get; set; } = token;

        public bool Exists { get; set; } = true;

        public UnityServerConfig? GetConfig()
        {
            return Exists ? new UnityServerConfig(Url, Token!) : null;
        }
    }

    // Stands in for the Editor's server: records which of the known tokens signed each request, and answers with
    // the status code that Respond gives, signed with the server's token.
    private sealed class FakeServer : HttpMessageHandler
    {
        public const string ResponseBody = "{\"message\":\"pong\"}";

        private static readonly string[] s_knownTokens = [OldToken, NewToken];

        public string Token { get; set; } = OldToken;

        // The token that responses are signed with; the server's token unless set.
        public string? ResponseToken { get; set; }

        public bool SignResponses { get; set; } = true;

        public bool ChangeBodyAfterSigning { get; set; }

        // How long the server takes before it answers.
        public TimeSpan Delay { get; set; } = TimeSpan.Zero;

        public Func<string?, HttpStatusCode> Respond { get; set; } = _ => HttpStatusCode.OK;

        public List<string> Uris { get; } = [];

        public List<string?> SignedWith { get; } = [];

        public List<string> Nonces { get; } = [];

        // The X-UniCortex-Content-SHA256 header of each signed request.
        public List<string> BodyHashes { get; } = [];

        public List<string> RawHeaders { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            await Task.Delay(Delay, cancellationToken);
            Uris.Add(request.RequestUri!.ToString());
            RawHeaders.Add(request.Headers.ToString());
            var nonce = GetHeader(request.Headers, UniCortexHttpHeaders.Nonce);
            var signature = GetHeader(request.Headers, UniCortexHttpHeaders.Signature);
            var bodyHash = GetHeader(request.Headers, UniCortexHttpHeaders.ContentSha256);
            var body = request.Content is null ? [] : await request.Content.ReadAsByteArrayAsync(cancellationToken);
            string? signedWith = null;
            if (nonce is not null && signature is not null && bodyHash is not null)
            {
                Nonces.Add(nonce);
                BodyHashes.Add(bodyHash);
                // As the Editor's server does: the signature covers the hash that the request names, and the body
                // must have that hash.
                if (bodyHash == UniCortexSignature.HashBody(body))
                {
                    signedWith = s_knownTokens.FirstOrDefault(token => UniCortexSignature.SignRequest(token, nonce,
                        request.Method.Method, request.RequestUri.PathAndQuery, bodyHash) == signature);
                }
            }

            SignedWith.Add(signedWith);
            var statusCode = Respond(signedWith);
            var responseBody = Encoding.UTF8.GetBytes(ResponseBody);
            var response = new HttpResponseMessage(statusCode)
            {
                Content = new ByteArrayContent(ChangeBodyAfterSigning ? Encoding.UTF8.GetBytes("{}") : responseBody)
            };
            if (SignResponses && nonce is not null)
            {
                response.Headers.Add(UniCortexHttpHeaders.Signature,
                    UniCortexSignature.SignResponse(ResponseToken ?? Token, nonce, (int)statusCode, responseBody));
            }

            return response;
        }

        private static string? GetHeader(System.Net.Http.Headers.HttpRequestHeaders headers, string name)
        {
            return headers.TryGetValues(name, out var values) ? string.Join(",", values) : null;
        }
    }
}
