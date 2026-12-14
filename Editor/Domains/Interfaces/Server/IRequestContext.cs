using System;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    internal interface IRequestContext
    {
        HttpMethodType HttpMethod { get; }
        string Path { get; }

        /// <summary>
        /// The path with the query, as the request line sent them (not decoded), which the request's signature covers.
        /// </summary>
        string PathAndQuery { get; }

        string GetQueryParameter(string name);

        /// <summary>
        /// Returns the value of a request header, or null when the request does not have it.
        /// </summary>
        string GetHeader(string name);

        /// <summary>
        /// Returns the body; it can be read more than once.
        /// </summary>
        Task<string> ReadBodyAsync();

        Task WriteResponseAsync(int statusCode, string json);

        /// <summary>
        /// Makes the responses written from now on carry the X-UniCortex-Signature header, with the value that the
        /// function computes from the status code and the body as written.
        /// </summary>
        void SignResponses(Func<int, byte[], string> computeSignature);
    }
}
