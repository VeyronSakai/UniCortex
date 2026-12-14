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
        private readonly Dictionary<(HttpMethodType method, string path),
            Func<IRequestContext, CancellationToken, Task>> _handlers = new();

        public void Register(HttpMethodType method, string path,
            Func<IRequestContext, CancellationToken, Task> handler)
        {
            var normalized = NormalizePath(path);
            _handlers[(method, normalized)] = handler;
        }

        /// <summary>
        /// Runs the handler registered for the method and path (ignoring a trailing slash), answering 404 when there
        /// is none, 400 when the handler throws ArgumentException and 500 for other exceptions. Cancellation is
        /// rethrown to the server.
        /// </summary>
        public async Task HandleRequestAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var method = context.HttpMethod;
            var path = NormalizePath(context.Path);

            try
            {
                if (_handlers.TryGetValue((method, path), out var handler))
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
