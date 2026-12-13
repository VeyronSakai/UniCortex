using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Lets through only the requests of local clients of the user who runs the Editor, before they are routed.
    /// Any request can run code in the Editor (through /csharp/execute), so web pages and processes of other OS
    /// accounts must not reach the handlers.
    /// </summary>
    internal sealed class RequestAccessGuard : IRequestRouter
    {
        private const string OriginHeader = "Origin";

        private const string WebPageRequestMessage =
            "Requests with an Origin header are not accepted: web pages must not drive the Editor.";

        private static readonly string s_invalidTokenMessage =
            $"Requests without a valid {UniCortexHttpHeaders.Token} header are not accepted. The token is in " +
            "Library/UniCortex/config.json, where the MCP server and the CLI read it, and changes every time the " +
            "server starts (including every domain reload).";

        private readonly IRequestRouter _router;
        private readonly string _token;

        public RequestAccessGuard(IRequestRouter router, string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                throw new ArgumentException("token is required.", nameof(token));
            }

            _router = router;
            _token = token;
        }

        /// <inheritdoc />
        public void Register(HttpMethodType method, string path,
            Func<IRequestContext, CancellationToken, Task> handler)
        {
            _router.Register(method, path, handler);
        }

        /// <summary>
        /// Answers 403 to a request from a web page and 401 to a request without the session's token; passes any
        /// other request to the router.
        /// </summary>
        public async Task HandleRequestAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            // Browsers add an Origin header to the requests that a web page sends, and other clients do not.
            // A web page can send a simple POST to localhost without a CORS preflight, so it could otherwise
            // drive the Editor while the user browses the web.
            // The token check below stops web pages too: a page cannot add a custom header to a request to another
            // origin without a preflight, which this server never approves. This check stays to tell the client
            // why the request is rejected, and in case the token leaks.
            if (!string.IsNullOrEmpty(context.GetHeader(OriginHeader)))
            {
                Debug.LogWarning($"[UniCortex] {context.HttpMethod} {context.Path} rejected: the request came " +
                                 "from a web page.");
                await context.WriteResponseAsync(HttpStatusCodes.Forbidden,
                    JsonUtility.ToJson(new ErrorResponse(WebPageRequestMessage)));
                return;
            }

            // The loopback address is reachable from every OS account on the machine; only the user can read the
            // token (Library/UniCortex/config.json is readable by its owner only).
            if (!IsSessionToken(context.GetHeader(UniCortexHttpHeaders.Token)))
            {
                Debug.LogWarning($"[UniCortex] {context.HttpMethod} {context.Path} rejected: the request has no " +
                                 $"valid {UniCortexHttpHeaders.Token} header.");
                await context.WriteResponseAsync(HttpStatusCodes.Unauthorized,
                    JsonUtility.ToJson(new ErrorResponse(s_invalidTokenMessage)));
                return;
            }

            await _router.HandleRequestAsync(context, cancellationToken);
        }

        /// <summary>
        /// Compares every character whatever the result, so that the time of the comparison does not tell how much
        /// of a guessed token is right. (CryptographicOperations.FixedTimeEquals is not in the .NET Framework
        /// profile that Editor assemblies are compiled against by default.)
        /// </summary>
        private bool IsSessionToken(string token)
        {
            if (token == null || token.Length != _token.Length)
            {
                return false;
            }

            var difference = 0;
            for (var i = 0; i < _token.Length; i++)
            {
                difference |= token[i] ^ _token[i];
            }

            return difference == 0;
        }
    }
}
