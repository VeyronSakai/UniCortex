using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Infrastructures;

/// <summary>
/// Adds the token of the Editor session to every request to the Editor's server, which answers 401 without it.
/// </summary>
public sealed class UnityServerTokenHandler(IUnityServerTokenProvider tokenProvider) : DelegatingHandler
{
    /// <summary>
    /// Adds the header unless the request already has it: HttpRequestHandler resends the same request, and adding
    /// the header again would give it two values, which the Editor rejects.
    /// </summary>
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (!request.Headers.Contains(UniCortexHttpHeaders.Token))
        {
            var token = tokenProvider.GetToken();
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Add(UniCortexHttpHeaders.Token, token);
            }
        }

        return base.SendAsync(request, cancellationToken);
    }
}
