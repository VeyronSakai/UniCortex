using System.Net;
using NUnit.Framework;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.Infrastructures;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Test.Infrastructures;

[TestFixture]
public class UnityServerTokenHandlerTest
{
    [Test]
    public async ValueTask SendAsync_AddsTokenHeader()
    {
        // Arrange
        var inner = new RecordingHandler();
        using var client = CreateClient(new FakeTokenProvider("test-token"), inner);

        // Act
        using var response = await client.GetAsync("http://127.0.0.1/");

        // Assert
        Assert.That(inner.Tokens, Is.EqualTo(new[] { "test-token" }));
    }

    [Test]
    public async ValueTask SendAsync_SendsCurrentToken_WhenRequestIsResent()
    {
        // Arrange
        // HttpRequestHandler resends the same request after a domain reload, which gives the server a new token.
        var tokenProvider = new FakeTokenProvider("old-token");
        var inner = new RecordingHandler();
        using var handler = new UnityServerTokenHandler(tokenProvider) { InnerHandler = inner };
        using var invoker = new HttpMessageInvoker(handler);
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://127.0.0.1/");
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();
        tokenProvider.Token = "new-token";

        // Act
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();

        // Assert
        Assert.That(inner.Tokens, Is.EqualTo(new[] { "old-token", "new-token" }));
    }

    [Test]
    public async ValueTask SendAsync_ResendsWithNewToken_WhenUnauthorizedAndTokenChanged()
    {
        // Arrange
        // The request read the token just before the Editor replaced it.
        var tokenProvider = new FakeTokenProvider("old-token");
        var inner = new RecordingHandler(request =>
        {
            tokenProvider.Token = "new-token";
            return HasToken(request, "new-token") ? HttpStatusCode.OK : HttpStatusCode.Unauthorized;
        });
        using var client = CreateClient(tokenProvider, inner);

        // Act
        using var response = await client.GetAsync("http://127.0.0.1/");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(inner.Tokens, Is.EqualTo(new[] { "old-token", "new-token" }));
    }

    [Test]
    public async ValueTask SendAsync_ReturnsUnauthorized_WhenTokenDidNotChange()
    {
        // Arrange
        var inner = new RecordingHandler(_ => HttpStatusCode.Unauthorized);
        using var client = CreateClient(new FakeTokenProvider("test-token"), inner);

        // Act
        using var response = await client.GetAsync("http://127.0.0.1/");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(inner.Tokens, Is.EqualTo(new[] { "test-token" }));
    }

    [Test]
    public async ValueTask SendAsync_SendsNoTokenHeader_WhenTokenIsUnknown()
    {
        // Arrange
        var inner = new RecordingHandler();
        using var client = CreateClient(new FakeTokenProvider(null), inner);

        // Act
        using var response = await client.GetAsync("http://127.0.0.1/");

        // Assert
        Assert.That(inner.Tokens, Is.EqualTo(new string?[] { null }));
    }

    private static HttpClient CreateClient(IUnityServerTokenProvider tokenProvider, HttpMessageHandler inner)
    {
        return new HttpClient(new UnityServerTokenHandler(tokenProvider) { InnerHandler = inner });
    }

    private static bool HasToken(HttpRequestMessage request, string token)
    {
        return request.Headers.TryGetValues(UniCortexHttpHeaders.Token, out var values) &&
               values.SequenceEqual(new[] { token });
    }

    private sealed class FakeTokenProvider(string? token) : IUnityServerTokenProvider
    {
        public string? Token { get; set; } = token;

        public string? GetToken()
        {
            return Token;
        }
    }

    // Records the token header of each request and answers with the status code that the function gives.
    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpStatusCode>? respond = null)
        : HttpMessageHandler
    {
        public List<string?> Tokens { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Tokens.Add(request.Headers.TryGetValues(UniCortexHttpHeaders.Token, out var values)
                ? string.Join(",", values)
                : null);
            return Task.FromResult(new HttpResponseMessage(respond?.Invoke(request) ?? HttpStatusCode.OK));
        }
    }
}
