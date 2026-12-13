using System.Threading.Tasks;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    internal interface IRequestContext
    {
        HttpMethodType HttpMethod { get; }
        string Path { get; }
        string GetQueryParameter(string name);

        /// <summary>
        /// Returns the value of a request header, or null when the request does not have it.
        /// </summary>
        string GetHeader(string name);
        Task<string> ReadBodyAsync();
        Task WriteResponseAsync(int statusCode, string json);
    }
}
