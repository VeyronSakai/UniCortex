#nullable enable

using System;
using System.Security.Cryptography;
using System.Text;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// The signatures that the Editor's server and its clients exchange instead of the session's token
    /// (UnityServerConfig.token): HMAC-SHA256 with the token as the key, as lowercase hex. A client proves that it
    /// knows the token without sending it, and the server proves the same in its response, so that a process that
    /// holds the port while the domain reloads can neither learn the token nor answer in the Editor's place.
    /// </summary>
    public static class UniCortexSignature
    {
        /// <summary>
        /// A new random value for one attempt of a request: 128 bits as hex, from a cryptographic random number
        /// generator. The server accepts each value once, so that a captured request cannot be sent again.
        /// </summary>
        public static string CreateNonce()
        {
            var bytes = new byte[16];
            using var random = RandomNumberGenerator.Create();
            random.GetBytes(bytes);
            return ToHex(bytes);
        }

        /// <summary>
        /// The signature of a request, over its method (uppercase, e.g. GET), its path with the query as sent, and
        /// the hash of its body (see HashBody), so that it cannot be moved to another request. It takes the hash
        /// rather than the body, so that the server can check it with the headers alone, before it reads the body.
        /// </summary>
        public static string SignRequest(string token, string nonce, string method, string pathAndQuery,
            string bodyHash)
        {
            return Sign(token, $"request\n{nonce}\n{method}\n{pathAndQuery}\n{bodyHash}");
        }

        /// <summary>
        /// The signature of the response to the request that sent the nonce, over its status code and its body.
        /// </summary>
        public static string SignResponse(string token, string nonce, int statusCode, byte[] body)
        {
            return Sign(token, $"response\n{nonce}\n{statusCode}\n{HashBody(body)}");
        }

        /// <summary>
        /// The SHA-256 of a body as lowercase hex, which a request sends in the X-UniCortex-Content-SHA256 header.
        /// </summary>
        public static string HashBody(byte[]? body)
        {
            using var sha256 = SHA256.Create();
            return ToHex(sha256.ComputeHash(body ?? Array.Empty<byte>()));
        }

        /// <summary>
        /// Compares every character whatever the result, so that the time of the comparison does not tell how much
        /// of a guessed signature is right. (CryptographicOperations.FixedTimeEquals is not in the .NET Framework
        /// profile that Editor assemblies are compiled against by default.)
        /// </summary>
        public static bool AreEqual(string? a, string? b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }

            var difference = 0;
            for (var i = 0; i < a.Length; i++)
            {
                difference |= a[i] ^ b[i];
            }

            return difference == 0;
        }

        private static string Sign(string token, string message)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(token));
            return ToHex(hmac.ComputeHash(Encoding.UTF8.GetBytes(message)));
        }

        private static string ToHex(byte[] bytes)
        {
            // Convert.ToHexStringLower, which CA1872 suggests, is not in .NET Standard 2.1, and Unity compiles this
            // file too. The same code runs on both sides, so that they cannot make different values.
#pragma warning disable CA1872
            return BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
#pragma warning restore CA1872
        }
    }
}
