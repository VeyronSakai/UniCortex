using System;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEngine;

namespace UniCortex.Editor.Handlers.AudioMixer
{
    /// <summary>
    /// Reading requests and writing responses shared by the AudioMixer handlers.
    /// </summary>
    internal static class AudioMixerRequests
    {
        /// <summary>
        /// Reads the JSON body. An empty body is answered with 400 naming the required fields, and null is returned.
        /// A body that is not valid JSON throws ArgumentException, which the router answers with 400.
        /// </summary>
        public static async Task<(T Request, string Body)> ReadBodyAsync<T>(IRequestContext context,
            params string[] requiredFields) where T : class
        {
            var body = await context.ReadBodyAsync();
            if (string.IsNullOrEmpty(body))
            {
                var fields = requiredFields.Length == 1
                    ? $"{requiredFields[0]} is required."
                    : $"{string.Join(", ", requiredFields)} are required.";
                await WriteErrorAsync(context, fields);
                return (null, body);
            }

            return (JsonUtility.FromJson<T>(body), body);
        }

        /// <summary>
        /// Answers 400 when value is empty. Returns true when it answered.
        /// </summary>
        public static async Task<bool> RejectIfEmptyAsync(IRequestContext context, string value,
            string fieldName)
        {
            if (!string.IsNullOrEmpty(value))
            {
                return false;
            }

            await WriteRequiredErrorAsync(context, fieldName);
            return true;
        }

        /// <summary>
        /// Answers 400 saying that the field is required.
        /// </summary>
        public static Task WriteRequiredErrorAsync(IRequestContext context, string fieldName)
        {
            return WriteErrorAsync(context, $"{fieldName} is required.");
        }

        /// <summary>
        /// Runs the operation and writes its result as JSON. An unsupported Unity version
        /// (InvalidOperationException) is answered with 400, so that the reason reaches the caller.
        /// </summary>
        public static async Task RespondAsync<TResponse>(IRequestContext context, Func<Task<TResponse>> operation)
        {
            TResponse response;
            try
            {
                response = await operation();
            }
            catch (InvalidOperationException ex)
            {
                await WriteErrorAsync(context, ex.Message);
                return;
            }

            await context.WriteResponseAsync(HttpStatusCodes.Ok, JsonUtility.ToJson(response));
        }

        private static Task WriteErrorAsync(IRequestContext context, string message)
        {
            return context.WriteResponseAsync(HttpStatusCodes.BadRequest,
                JsonUtility.ToJson(new ErrorResponse(message)));
        }
    }
}
