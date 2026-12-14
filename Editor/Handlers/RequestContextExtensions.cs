using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEngine;

namespace UniCortex.Editor.Handlers
{
    /// <summary>
    /// Reads JSON requests and writes JSON responses in the forms that every handler uses.
    /// </summary>
    internal static class RequestContextExtensions
    {
        /// <summary>
        /// Reads the body as JSON, or returns null when the body is empty.
        /// </summary>
        public static async Task<T> ReadJsonBodyAsync<T>(this IRequestContext context) where T : class
        {
            var body = await context.ReadBodyAsync();
            return string.IsNullOrEmpty(body) ? null : JsonUtility.FromJson<T>(body);
        }

        /// <summary>
        /// Writes the response body as JSON with the status code.
        /// </summary>
        public static Task WriteJsonAsync<T>(this IRequestContext context, int statusCode, T response)
        {
            return context.WriteResponseAsync(statusCode, JsonUtility.ToJson(response));
        }

        /// <summary>
        /// Writes the response body as JSON with 200 OK.
        /// </summary>
        public static Task WriteOkAsync<T>(this IRequestContext context, T response)
        {
            return context.WriteJsonAsync(HttpStatusCodes.Ok, response);
        }

        /// <summary>
        /// Writes an <see cref="ErrorResponse"/> with the message and the status code.
        /// </summary>
        public static Task WriteErrorAsync(this IRequestContext context, int statusCode, string message)
        {
            return context.WriteJsonAsync(statusCode, new ErrorResponse(message));
        }

        /// <summary>
        /// Writes an <see cref="ErrorResponse"/> with the message and 400 Bad Request.
        /// </summary>
        public static Task WriteBadRequestAsync(this IRequestContext context, string message)
        {
            return context.WriteErrorAsync(HttpStatusCodes.BadRequest, message);
        }
    }
}
