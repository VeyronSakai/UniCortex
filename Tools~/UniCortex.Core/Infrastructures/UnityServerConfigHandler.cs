using System.Net;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using UniCortex.Core.Domains;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Infrastructures;

/// <summary>
/// Sends every attempt of a request to the Editor's server at the address that config.json holds at that moment,
/// signed with the token it holds at that moment, and lets through only responses that the server signed with the
/// same token. The server answers 401 to a request without a valid signature.
/// </summary>
public sealed class UnityServerConfigHandler(IUnityServerConfigProvider configProvider) : DelegatingHandler
{
    private static readonly string s_unauthorizedMessage =
        "The Unity Editor did not accept the request's signature, or the response did not come from the Unity " +
        "Editor. The signature is made with the token in Library/UniCortex/config.json, which changes every time " +
        "the Editor's server starts.";

    /// <summary>
    /// The Editor creates a new token every time its server starts, which includes every domain reload, and it may
    /// move to another port: when the Editor restarts, or when its port was taken while the domain reloaded.
    /// HttpRequestHandler resends the same request until the server answers, so each attempt reads the file again.
    /// The address and the token come from one read, so that a request signed with a token is never sent to a port
    /// that the token was not issued for. A 401 is resent once if the file changed meanwhile, since the attempt may
    /// have read it just before the Editor replaced it.
    /// </summary>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var config = configProvider.GetConfig();
        var response = await SendSignedAsync(request, config, cancellationToken);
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
        return await SendSignedAsync(request, currentConfig, cancellationToken);
    }

    /// <summary>
    /// Sends one attempt. A response without a valid signature did not come from the Editor's request handlers: the
    /// listener answers by itself while it is closing, and another process may hold the port while the domain
    /// reloads. It is not passed on: an exception makes HttpRequestHandler resend the request, and a 401 is replaced
    /// by one with a message of this client's own, since its body cannot be trusted.
    /// </summary>
    private async Task<HttpResponseMessage> SendSignedAsync(HttpRequestMessage request, UnityServerConfig? config,
        CancellationToken cancellationToken)
    {
        var nonce = await ApplyAsync(request, config, cancellationToken);
        var response = await base.SendAsync(request, cancellationToken);
        if (nonce is not null && await IsSignedAsync(response, config!.token, nonce, cancellationToken))
        {
            return response;
        }

        var statusCode = response.StatusCode;
        response.Dispose();
        if (statusCode == HttpStatusCode.Unauthorized)
        {
            return CreateUnauthorizedResponse(request);
        }

        throw new HttpRequestException("The response did not come from the Unity Editor.");
    }

    /// <summary>
    /// Sets the address and the signature of this attempt, and returns its nonce. The headers are replaced rather
    /// than added: the same request is sent more than once, and the Editor rejects a header with two values. Without
    /// a usable address or token in the file (the Editor is not running), the request keeps its address and goes
    /// unsigned, so that HttpRequestHandler resends it until the Editor writes the file again; null is returned then.
    /// </summary>
    private static async Task<string?> ApplyAsync(HttpRequestMessage request, UnityServerConfig? config,
        CancellationToken cancellationToken)
    {
        request.Headers.Remove(UniCortexHttpHeaders.Nonce);
        request.Headers.Remove(UniCortexHttpHeaders.Signature);
        if (config is null || request.RequestUri is null || string.IsNullOrEmpty(config.token) ||
            !UnityServerUrlProvider.IsIPv4LoopbackHttpUrl(config.serverUrl))
        {
            return null;
        }

        var serverUri = new Uri(config.serverUrl);
        if (request.RequestUri.Port != serverUri.Port || request.RequestUri.Host != serverUri.Host)
        {
            request.RequestUri = new UriBuilder(request.RequestUri) { Host = serverUri.Host, Port = serverUri.Port }.Uri;
        }

        var body = request.Content is null
            ? []
            : await request.Content.ReadAsByteArrayAsync(cancellationToken);
        var nonce = UniCortexSignature.CreateNonce();
        var signature = UniCortexSignature.SignRequest(config.token, nonce, request.Method.Method,
            request.RequestUri.PathAndQuery, body);
        request.Headers.Add(UniCortexHttpHeaders.Nonce, nonce);
        request.Headers.Add(UniCortexHttpHeaders.Signature, signature);
        return nonce;
    }

    private static async Task<bool> IsSignedAsync(HttpResponseMessage response, string token, string nonce,
        CancellationToken cancellationToken)
    {
        if (!response.Headers.TryGetValues(UniCortexHttpHeaders.Signature, out var values))
        {
            return false;
        }

        // Buffers the body, which the caller then reads from the buffer.
        var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var expected = UniCortexSignature.SignResponse(token, nonce, (int)response.StatusCode, body);
        return UniCortexSignature.AreEqual(string.Join(",", values), expected);
    }

    private static HttpResponseMessage CreateUnauthorizedResponse(HttpRequestMessage request)
    {
        return new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            RequestMessage = request,
            Content = new StringContent(JsonSerializer.Serialize(new ErrorResponse(s_unauthorizedMessage),
                JsonOptions.Default), Encoding.UTF8, MediaTypeNames.Application.Json)
        };
    }
}
