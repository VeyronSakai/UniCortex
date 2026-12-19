using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Tests.TestDoubles
{
    // IMPORTANT: Async methods must return synchronously completed tasks
    // (Task.CompletedTask / Task.FromResult). Do NOT use Task.Yield() or any
    // truly asynchronous construct here. Tests call .GetAwaiter().GetResult()
    // which blocks the thread. Under Unity's UnitySynchronizationContext the
    // continuation from Task.Yield() would be posted back to the blocked
    // thread, causing a deadlock.
    //
    // Async test methods ([Test] async Task) are not reliably supported until
    // Unity Test Framework 1.3+ (Unity 2023.1+). With Test Framework 1.1.x,
    // the synchronous-blocking + completed-task pattern used here is the
    // safest approach.
    internal sealed class FakeRequestContext : IRequestContext
    {
        public HttpMethodType HttpMethod { get; }
        public string Path { get; }
        public string Body { get; }

        public string PathAndQuery => Path;

        public int ResponseStatusCode { get; private set; }
        public string ResponseBody { get; private set; }

        /// <summary>
        /// The X-UniCortex-Signature header of the response, or null when responses are not signed.
        /// </summary>
        public string ResponseSignature { get; private set; }

        /// <summary>
        /// Whether ReadBodyAsync was called.
        /// </summary>
        public bool IsBodyRead { get; private set; }

        private Func<int, byte[], string> _computeSignature;

        public FakeRequestContext(HttpMethodType httpMethod, string path, string body = "")
        {
            HttpMethod = httpMethod;
            Path = path;
            Body = body;
        }

        private readonly Dictionary<string, string> _queryParameters = new();

        public void SetQueryParameter(string name, string value)
        {
            _queryParameters[name] = value;
        }

        public string GetQueryParameter(string name)
        {
            _queryParameters.TryGetValue(name, out var value);
            return value;
        }

        private readonly Dictionary<string, string> _headers = new(StringComparer.OrdinalIgnoreCase);

        public void SetHeader(string name, string value)
        {
            _headers[name] = value;
        }

        public string GetHeader(string name)
        {
            _headers.TryGetValue(name, out var value);
            return value;
        }

        public Task<string> ReadBodyAsync()
        {
            IsBodyRead = true;
            return Task.FromResult(Body);
        }

        /// <summary>
        /// The exception that WriteResponseAsync throws, as when the sender has closed the connection; none if null.
        /// </summary>
        public Exception WriteResponseException { get; set; }

        public Task WriteResponseAsync(int statusCode, string json)
        {
            if (WriteResponseException != null)
            {
                throw WriteResponseException;
            }

            ResponseStatusCode = statusCode;
            ResponseBody = json;
            ResponseSignature = _computeSignature?.Invoke(statusCode, System.Text.Encoding.UTF8.GetBytes(json));
            return Task.CompletedTask;
        }

        public void SignResponses(Func<int, byte[], string> computeSignature)
        {
            _computeSignature = computeSignature;
        }

    }
}
