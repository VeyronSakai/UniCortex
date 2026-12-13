using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    internal sealed class RequestRouter : IRequestRouter
    {
        private const string OriginHeader = "Origin";

        private const string WebPageRequestMessage =
            "Requests with an Origin header are not accepted: web pages must not drive the Editor.";

        private readonly Dictionary<(HttpMethodType method, string path),
            Func<IRequestContext, CancellationToken, Task>> _handlers = new();

        public void Register(HttpMethodType method, string path,
            Func<IRequestContext, CancellationToken, Task> handler)
        {
            var normalized = NormalizePath(path);
            _handlers[(method, normalized)] = handler;
        }

        public async Task HandleRequestAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var method = context.HttpMethod;
            var path = NormalizePath(context.Path);

            try
            {
                // Browsers add an Origin header to the requests that a web page sends, and other clients do not.
                // A web page can send a simple POST to localhost without a CORS preflight, so it could otherwise
                // drive the Editor (and run any code through /csharp/execute) while the user browses the web.
                if (!string.IsNullOrEmpty(context.GetHeader(OriginHeader)))
                {
                    Debug.LogWarning($"[UniCortex] {method} {path} rejected: the request came from a web page.");
                    await context.WriteResponseAsync(HttpStatusCodes.Forbidden,
                        JsonUtility.ToJson(new ErrorResponse(WebPageRequestMessage)));
                }
                else if (_handlers.TryGetValue((method, path), out var handler))
                {
                    await handler(context, cancellationToken);
                }
                else
                {
                    await context.WriteResponseAsync(HttpStatusCodes.NotFound,
                        JsonUtility.ToJson(new ErrorResponse("Not found")));
                }
            }
            catch (ArgumentException ex)
            {
                Debug.LogWarning($"[UniCortex] {method} {path} invalid request: {ex.Message}");
                await context.WriteResponseAsync(HttpStatusCodes.BadRequest,
                    JsonUtility.ToJson(new ErrorResponse($"Invalid request: {ex.Message}")));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[UniCortex] {method} {path} failed: {ex}");
                await RequestExceptionResponder.RespondAsync(context, ex);
            }
        }

        private static string NormalizePath(string path)
        {
            var trimmed = path.TrimEnd('/');
            return string.IsNullOrEmpty(trimmed) ? "/" : trimmed;
        }
    }
}
