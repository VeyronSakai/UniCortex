using System.Net;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Infrastructures;

/// <summary>
/// Adds the token of the Editor's server to every request to it, which answers 401 without it.
/// </summary>
public sealed class UnityServerTokenHandler(IUnityServerTokenProvider tokenProvider) : DelegatingHandler
{
    /// <summary>
    /// Sets the token that the file holds now on every attempt: the Editor creates a new token every time its server
    /// starts, which includes every domain reload, and HttpRequestHandler resends the same request until the server
    /// answers. A 401 is resent once if the token changed meanwhile, since the request may have read the token just
    /// before the Editor replaced it.
    /// </summary>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var token = SetToken(request);
        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        var currentToken = tokenProvider.GetToken();
        if (string.IsNullOrEmpty(currentToken) || currentToken == token)
        {
            return response;
        }

        response.Dispose();
        SetToken(request);
        return await base.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Replaces the header rather than adding another value: the same request is sent more than once, and the Editor
    /// rejects a header with two values.
    /// </summary>
    private string? SetToken(HttpRequestMessage request)
    {
        request.Headers.Remove(UniCortexHttpHeaders.Token);
        var token = tokenProvider.GetToken();
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Add(UniCortexHttpHeaders.Token, token);
        }

        return token;
    }
}
