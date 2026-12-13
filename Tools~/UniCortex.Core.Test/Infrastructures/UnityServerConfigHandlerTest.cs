using System.Net;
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

    [Test]
    public async ValueTask SendAsync_AddsTokenHeader()
    {
        // Arrange
        var inner = new RecordingHandler();
        using var client = CreateClient(new FakeConfigProvider(OldUrl, "test-token"), inner);

        // Act
        using var response = await client.GetAsync($"{OldUrl}/ping");

        // Assert
        Assert.That(inner.Tokens, Is.EqualTo(new[] { "test-token" }));
        Assert.That(inner.Uris, Is.EqualTo(new[] { $"{OldUrl}/ping" }));
    }

    [Test]
    public async ValueTask SendAsync_SendsCurrentToken_WhenRequestIsResent()
    {
        // Arrange
        // HttpRequestHandler resends the same request after a domain reload, which gives the server a new token.
        var configProvider = new FakeConfigProvider(OldUrl, "old-token");
        var inner = new RecordingHandler();
        using var invoker = CreateInvoker(configProvider, inner);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{OldUrl}/ping");
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();
        configProvider.Token = "new-token";

        // Act
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();

        // Assert
        Assert.That(inner.Tokens, Is.EqualTo(new[] { "old-token", "new-token" }));
    }

    [Test]
    public async ValueTask SendAsync_SendsToCurrentAddress_WhenServerMovedToAnotherPort()
    {
        // Arrange
        // The Editor restarted, or its port was taken while the domain reloaded: the new token is valid only at the
        // new port, and another process may listen on the old one.
        var configProvider = new FakeConfigProvider(OldUrl, "old-token");
        var inner = new RecordingHandler();
        using var invoker = CreateInvoker(configProvider, inner);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{OldUrl}/editor/status?verbose=true");
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();
        configProvider.Url = NewUrl;
        configProvider.Token = "new-token";

        // Act
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();

        // Assert
        Assert.That(inner.Uris,
            Is.EqualTo(new[] { $"{OldUrl}/editor/status?verbose=true", $"{NewUrl}/editor/status?verbose=true" }));
        Assert.That(inner.Tokens, Is.EqualTo(new[] { "old-token", "new-token" }));
    }

    [Test]
    public async ValueTask SendAsync_SendsNoTokenToOldAddress_WhenConfigFileIsGone()
    {
        // Arrange
        // The Editor quit and deleted the file, and another process may listen on its port.
        var configProvider = new FakeConfigProvider(OldUrl, "old-token");
        var inner = new RecordingHandler();
        using var invoker = CreateInvoker(configProvider, inner);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{OldUrl}/ping");
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();
        configProvider.Exists = false;

        // Act
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();

        // Assert
        Assert.That(inner.Uris, Is.EqualTo(new[] { $"{OldUrl}/ping", $"{OldUrl}/ping" }));
        Assert.That(inner.Tokens, Is.EqualTo(new[] { "old-token", null }));
    }

    [Test]
    public async ValueTask SendAsync_SendsNoToken_WhenServerUrlIsNotLoopback()
    {
        // Arrange
        var inner = new RecordingHandler();
        using var client = CreateClient(new FakeConfigProvider("http://192.168.0.10:50001", "test-token"), inner);

        // Act
        using var response = await client.GetAsync($"{OldUrl}/ping");

        // Assert
        Assert.That(inner.Uris, Is.EqualTo(new[] { $"{OldUrl}/ping" }));
        Assert.That(inner.Tokens, Is.EqualTo(new string?[] { null }));
    }

    [Test]
    public async ValueTask SendAsync_ResendsWithNewToken_WhenUnauthorizedAndTokenChanged()
    {
        // Arrange
        // The request read the token just before the Editor replaced it.
        var configProvider = new FakeConfigProvider(OldUrl, "old-token");
        var inner = new RecordingHandler(request =>
        {
            configProvider.Token = "new-token";
            return HasToken(request, "new-token") ? HttpStatusCode.OK : HttpStatusCode.Unauthorized;
        });
        using var client = CreateClient(configProvider, inner);

        // Act
        using var response = await client.GetAsync($"{OldUrl}/ping");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(inner.Tokens, Is.EqualTo(new[] { "old-token", "new-token" }));
    }

    [Test]
    public async ValueTask SendAsync_ResendsToNewAddress_WhenUnauthorizedAndServerMoved()
    {
        // Arrange
        var configProvider = new FakeConfigProvider(OldUrl, "old-token");
        var inner = new RecordingHandler(request =>
        {
            configProvider.Url = NewUrl;
            configProvider.Token = "new-token";
            return request.RequestUri!.ToString().StartsWith(NewUrl) ? HttpStatusCode.OK : HttpStatusCode.Unauthorized;
        });
        using var client = CreateClient(configProvider, inner);

        // Act
        using var response = await client.GetAsync($"{OldUrl}/ping");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(inner.Uris, Is.EqualTo(new[] { $"{OldUrl}/ping", $"{NewUrl}/ping" }));
        Assert.That(inner.Tokens, Is.EqualTo(new[] { "old-token", "new-token" }));
    }

    [Test]
    public async ValueTask SendAsync_ReturnsUnauthorized_WhenConfigDidNotChange()
    {
        // Arrange
        var inner = new RecordingHandler(_ => HttpStatusCode.Unauthorized);
        using var client = CreateClient(new FakeConfigProvider(OldUrl, "test-token"), inner);

        // Act
        using var response = await client.GetAsync($"{OldUrl}/ping");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(inner.Tokens, Is.EqualTo(new[] { "test-token" }));
    }

    [Test]
    public async ValueTask SendAsync_SendsNoTokenHeader_WhenTokenIsUnknown()
    {
        // Arrange
        var inner = new RecordingHandler();
        using var client = CreateClient(new FakeConfigProvider(OldUrl, null), inner);

        // Act
        using var response = await client.GetAsync($"{OldUrl}/ping");

        // Assert
        Assert.That(inner.Tokens, Is.EqualTo(new string?[] { null }));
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

    private static bool HasToken(HttpRequestMessage request, string token)
    {
        return request.Headers.TryGetValues(UniCortexHttpHeaders.Token, out var values) &&
               values.SequenceEqual(new[] { token });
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

    // Records the address and the token header of each request, and answers with the status code that the function
    // gives.
    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpStatusCode>? respond = null)
        : HttpMessageHandler
    {
        public List<string> Uris { get; } = [];

        public List<string?> Tokens { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Uris.Add(request.RequestUri!.ToString());
            Tokens.Add(request.Headers.TryGetValues(UniCortexHttpHeaders.Token, out var values)
                ? string.Join(",", values)
                : null);
            return Task.FromResult(new HttpResponseMessage(respond?.Invoke(request) ?? HttpStatusCode.OK));
        }
    }
}
