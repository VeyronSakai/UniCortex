using System.Net;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Infrastructures;

/// <summary>
/// Sends every attempt of a request to the Editor's server at the address that config.json holds at that moment,
/// with the token it holds at that moment. The server answers 401 without the token.
/// </summary>
public sealed class UnityServerConfigHandler(IUnityServerConfigProvider configProvider) : DelegatingHandler
{
    /// <summary>
    /// The Editor's server gets a new token and a new port every time it starts, which includes every domain reload.
    /// HttpRequestHandler resends the same request until the server answers, and this handler sits inside it, so it
    /// runs for every attempt and each attempt reads the file again: while the domain reloads, attempts still go to
    /// the old port and fail, and once the Editor has written the file, the next attempt goes to the new port with
    /// the new token.
    /// The address and the token come from one read, so that a token is never sent to a port that it was not issued
    /// for, which another OS account may listen on by then. A 401 is resent once if the file changed meanwhile, since
    /// the attempt may have read it just before the Editor replaced it.
    /// </summary>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var config = configProvider.GetConfig();
        Apply(request, config);
        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        var currentConfig = configProvider.GetConfig();
        if (string.IsNullOrEmpty(currentConfig?.token) ||
            (currentConfig.token == config?.token && currentConfig.serverUrl == config?.serverUrl))
        {
            return response;
        }

        response.Dispose();
        Apply(request, currentConfig);
        return await base.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Replaces the header rather than adding another value: the same request is sent more than once, and the Editor
    /// rejects a header with two values. Without a usable address in the file (the Editor is not running), the
    /// request keeps its address and goes without a token, so that HttpRequestHandler resends it until the Editor
    /// writes the file again.
    /// </summary>
    private static void Apply(HttpRequestMessage request, UnityServerConfig? config)
    {
        request.Headers.Remove(UniCortexHttpHeaders.Token);
        if (config is null || request.RequestUri is null ||
            !UnityServerUrlProvider.IsIPv4LoopbackHttpUrl(config.serverUrl))
        {
            return;
        }

        var serverUri = new Uri(config.serverUrl);
        if (request.RequestUri.Port != serverUri.Port || request.RequestUri.Host != serverUri.Host)
        {
            request.RequestUri = new UriBuilder(request.RequestUri) { Host = serverUri.Host, Port = serverUri.Port }.Uri;
        }

        if (!string.IsNullOrEmpty(config.token))
        {
            request.Headers.Add(UniCortexHttpHeaders.Token, config.token);
        }
    }
}
