using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Infrastructures;

/// <summary>
/// Adds the token of the Editor session to every request to the Editor's server, which answers 401 without it.
/// </summary>
public sealed class UnityServerTokenHandler(IUnityServerTokenProvider tokenProvider) : DelegatingHandler
{
    /// <summary>
    /// Sets the header on each attempt, inside the retries of HttpRequestHandler, so that a resent request carries
    /// the token that the Editor wrote last.
    /// </summary>
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        request.Headers.Remove(UniCortexHttpHeaders.Token);
        var token = tokenProvider.GetToken();
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Add(UniCortexHttpHeaders.Token, token);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
