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
        using var response = await client.GetAsync("http://localhost/");

        // Assert
        Assert.That(inner.Tokens, Is.EqualTo(new[] { "test-token" }));
    }

    [Test]
    public async ValueTask SendAsync_ReplacesTokenHeader_WhenRequestIsResent()
    {
        // Arrange
        // HttpRequestHandler resends the same request after a domain reload.
        var tokenProvider = new FakeTokenProvider("old-token");
        var inner = new RecordingHandler();
        using var handler = new UnityServerTokenHandler(tokenProvider) { InnerHandler = inner };
        using var invoker = new HttpMessageInvoker(handler);
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/");
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();
        tokenProvider.Token = "new-token";

        // Act
        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();

        // Assert
        Assert.That(inner.Tokens, Is.EqualTo(new[] { "old-token", "new-token" }));
    }

    [Test]
    public async ValueTask SendAsync_SendsNoTokenHeader_WhenTokenIsUnknown()
    {
        // Arrange
        var inner = new RecordingHandler();
        using var client = CreateClient(new FakeTokenProvider(null), inner);

        // Act
        using var response = await client.GetAsync("http://localhost/");

        // Assert
        Assert.That(inner.Tokens, Is.EqualTo(new string?[] { null }));
    }

    private static HttpClient CreateClient(IUnityServerTokenProvider tokenProvider, HttpMessageHandler inner)
    {
        return new HttpClient(new UnityServerTokenHandler(tokenProvider) { InnerHandler = inner });
    }

    private sealed class FakeTokenProvider(string? token) : IUnityServerTokenProvider
    {
        public string? Token { get; set; } = token;

        public string? GetToken()
        {
            return Token;
        }
    }

    // Records the token header of each request.
    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<string?> Tokens { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Tokens.Add(request.Headers.TryGetValues(UniCortexHttpHeaders.Token, out var values)
                ? string.Join(",", values)
                : null);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
