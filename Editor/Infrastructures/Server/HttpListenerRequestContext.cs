using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Infrastructures
{
    internal sealed class HttpListenerRequestContext : IRequestContext
    {
        /// <summary>
        /// The body of a request without one, such as every GET: reading the empty stream would allocate the
        /// buffers of a StreamReader (about 5 KB) for nothing.
        /// </summary>
        private static readonly Task<string> s_emptyBody = Task.FromResult(string.Empty);

        private readonly HttpListenerContext _context;
        private Task<string> _body;
        private Func<int, byte[], string> _computeSignature;

        public HttpListenerRequestContext(HttpListenerContext context, HttpMethodType method)
        {
            _context = context;
            HttpMethod = method;
        }

        /// <summary>
        /// Returns false for a method that the server does not serve (OPTIONS, HEAD, PUT, ...). Any sender can
        /// choose the method, so this does not throw; Enum.TryParse is not used because it also accepts numbers.
        /// </summary>
        public static bool TryParseMethod(string name, out HttpMethodType method)
        {
            if (string.Equals(name, "GET", StringComparison.OrdinalIgnoreCase))
            {
                method = HttpMethodType.Get;
                return true;
            }

            method = HttpMethodType.Post;
            return string.Equals(name, "POST", StringComparison.OrdinalIgnoreCase);
        }

        public HttpMethodType HttpMethod { get; }

        public string Path => _context.Request.Url.AbsolutePath;

        public string PathAndQuery => _context.Request.RawUrl;

        public string GetQueryParameter(string name)
        {
            return _context.Request.QueryString[name];
        }

        public string GetHeader(string name)
        {
            return _context.Request.Headers[name];
        }

        /// <summary>
        /// Read once and kept: RequestAccessGuard reads the body to check it against the request's signature before
        /// the handler reads it.
        /// </summary>
        public Task<string> ReadBodyAsync()
        {
            return _body ??= _context.Request.HasEntityBody ? ReadBodyFromStreamAsync() : s_emptyBody;
        }

        public async Task WriteResponseAsync(int statusCode, string json)
        {
            var response = _context.Response;
            response.StatusCode = statusCode;
            response.ContentType = "application/json; charset=utf-8";
            var buffer = Encoding.UTF8.GetBytes(json);
            response.ContentLength64 = buffer.Length;
            if (_body == null && _context.Request.HasEntityBody)
            {
                // RequestAccessGuard rejected the request without reading its body. To keep the connection for the
                // next request, HttpListener would read the rest of the body while the response closes, for as long
                // as the sender keeps sending, and the server handles one request at a time. Closing the connection
                // leaves the body unread.
                response.KeepAlive = false;
            }

            if (_computeSignature != null)
            {
                response.Headers[UniCortexHttpHeaders.Signature] = _computeSignature(statusCode, buffer);
            }

            try
            {
                await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
            }
            finally
            {
                response.OutputStream.Close();
            }
        }

        public void SignResponses(Func<int, byte[], string> computeSignature)
        {
            _computeSignature = computeSignature;
        }

        private async Task<string> ReadBodyFromStreamAsync()
        {
            using var reader = new StreamReader(_context.Request.InputStream, Encoding.UTF8);
            return await reader.ReadToEndAsync();
        }
    }
}
