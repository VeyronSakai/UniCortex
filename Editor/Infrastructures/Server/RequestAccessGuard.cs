using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Lets through only the requests of local clients of the user who runs the Editor, before they are routed, and
    /// signs the responses to them. Any request can change the project and drive the Editor, so web pages and
    /// processes of other OS accounts must not reach the handlers; and clients check the signature, so that a process
    /// that holds the port while the domain reloads cannot answer in the Editor's place.
    /// </summary>
    internal sealed class RequestAccessGuard : IRequestRouter
    {
        private const string OriginHeader = "Origin";

        private const string WebPageRequestMessage =
            "Requests with an Origin header are not accepted: web pages must not drive the Editor.";

        private static readonly string s_invalidSignatureMessage =
            $"Requests without a valid {UniCortexHttpHeaders.Signature} header, with an " +
            $"{UniCortexHttpHeaders.Nonce} header that was sent before, or with a body other than the one that the " +
            $"{UniCortexHttpHeaders.ContentSha256} header names, are not accepted. The signature is made with " +
            "the token in Library/UniCortex/config.json, where the MCP server and the CLI read it, and the token " +
            "changes every time the server starts (including every domain reload).";

        private readonly IRequestRouter _router;
        private readonly string _token;

        /// <summary>
        /// The nonces of the requests accepted since the server started. The token changes with every start, so a
        /// nonce accepted before cannot be signed with this token anyway.
        /// </summary>
        private readonly HashSet<string> _acceptedNonces = new();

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
        /// Answers 403 to a request from a web page and 401 to a request without a valid signature; passes any other
        /// request to the router, with its responses signed.
        /// </summary>
        public async Task HandleRequestAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            // Browsers add an Origin header to the requests that a web page sends, and other clients do not.
            // A web page can send a simple POST to localhost without a CORS preflight, so it could otherwise
            // drive the Editor while the user browses the web.
            // The signature check below stops web pages too: a page cannot add a custom header to a request to
            // another origin without a preflight, which this server never approves. This check stays to tell the
            // client why the request is rejected, and in case the token leaks.
            if (!string.IsNullOrEmpty(context.GetHeader(OriginHeader)))
            {
                // The log does not have the request's path, here and below: a sender without the token chooses
                // it, and the agent reads the Console (GET /console/logs), whose text must not come from such a sender.
                Debug.LogWarning("[UniCortex] A request was rejected: it came from a web page.");
                await TryWriteRejectionAsync(context, HttpStatusCodes.Forbidden, WebPageRequestMessage);
                return;
            }

            // The loopback address is reachable from every OS account on the machine; only the user can read the
            // token (Library/UniCortex/config.json is readable by its owner only).
            // The body is read only once the headers have shown that the sender knows the token: the server handles
            // one request at a time, so a sender without the token must not be able to make it wait for a body.
            var nonce = context.GetHeader(UniCortexHttpHeaders.Nonce);
            var bodyHash = context.GetHeader(UniCortexHttpHeaders.ContentSha256);
            if (!IsSigned(context, nonce, bodyHash) || !AcceptNonce(nonce) ||
                !await HasSignedBodyAsync(context, bodyHash))
            {
                Debug.LogWarning("[UniCortex] A request was rejected: it has no valid " +
                                 $"{UniCortexHttpHeaders.Signature} header, its {UniCortexHttpHeaders.Nonce} was " +
                                 "sent before, or its body is not the one that was signed.");
                await TryWriteRejectionAsync(context, HttpStatusCodes.Unauthorized, s_invalidSignatureMessage);
                return;
            }

            // Every response from here on is signed, including the error responses that HttpListenerServer writes
            // when a handler throws or the request is cancelled.
            context.SignResponses((statusCode, body) =>
                UniCortexSignature.SignResponse(_token, nonce, statusCode, body));
            await _router.HandleRequestAsync(context, cancellationToken);
        }

        /// <summary>
        /// Writes the response to a rejected request, and drops it when the sender has closed the connection. The
        /// exception of such a write would reach HttpListenerServer, which logs it as an error: a sender without the
        /// token could then add errors to the Console, which the agent reads (GET /console/logs), by resetting
        /// its connections. The rejection itself is already logged as a warning.
        /// </summary>
        private static async Task TryWriteRejectionAsync(IRequestContext context, int statusCode, string message)
        {
            try
            {
                await context.WriteResponseAsync(statusCode, JsonUtility.ToJson(new ErrorResponse(message)));
            }
            catch (HttpListenerException)
            {
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }

        /// <summary>
        /// Checks the signature with the headers alone: it covers the hash of the body that the request names, and
        /// HasSignedBodyAsync then checks the body against that hash.
        /// </summary>
        private bool IsSigned(IRequestContext context, string nonce, string bodyHash)
        {
            var signature = context.GetHeader(UniCortexHttpHeaders.Signature);
            if (string.IsNullOrEmpty(nonce) || string.IsNullOrEmpty(signature) || string.IsNullOrEmpty(bodyHash))
            {
                return false;
            }

            var method = context.HttpMethod.ToString().ToUpperInvariant();
            var expected = UniCortexSignature.SignRequest(_token, nonce, method, context.PathAndQuery, bodyHash);
            return UniCortexSignature.AreEqual(signature, expected);
        }

        private static async Task<bool> HasSignedBodyAsync(IRequestContext context, string bodyHash)
        {
            var body = Encoding.UTF8.GetBytes(await context.ReadBodyAsync());
            return UniCortexSignature.AreEqual(UniCortexSignature.HashBody(body), bodyHash);
        }

        /// <summary>
        /// Records the nonce of a request whose signature is valid, and returns false when it was accepted before:
        /// a process that captured a request (e.g. while it held the port) must not be able to send it again. This
        /// runs before the body is read, so such a process cannot make the server wait for a body either.
        /// </summary>
        private bool AcceptNonce(string nonce)
        {
            lock (_acceptedNonces)
            {
                return _acceptedNonces.Add(nonce);
            }
        }
    }
}
