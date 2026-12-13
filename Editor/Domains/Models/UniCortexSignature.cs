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
            using (var random = RandomNumberGenerator.Create())
            {
                random.GetBytes(bytes);
            }

            return ToHex(bytes);
        }

        /// <summary>
        /// The signature of a request, over its method (uppercase, e.g. GET), its path with the query as sent, and
        /// its body, so that it cannot be moved to another request.
        /// </summary>
        public static string SignRequest(string token, string nonce, string method, string pathAndQuery, byte[] body)
        {
            return Sign(token, $"request\n{nonce}\n{method}\n{pathAndQuery}\n{Hash(body)}");
        }

        /// <summary>
        /// The signature of the response to the request that sent the nonce, over its status code and its body.
        /// </summary>
        public static string SignResponse(string token, string nonce, int statusCode, byte[] body)
        {
            return Sign(token, $"response\n{nonce}\n{statusCode}\n{Hash(body)}");
        }

        /// <summary>
        /// Compares every character whatever the result, so that the time of the comparison does not tell how much
        /// of a guessed signature is right. (CryptographicOperations.FixedTimeEquals is not in the .NET Framework
        /// profile that Editor assemblies are compiled against by default.)
        /// </summary>
        public static bool AreEqual(string a, string b)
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
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(token)))
            {
                return ToHex(hmac.ComputeHash(Encoding.UTF8.GetBytes(message)));
            }
        }

        private static string Hash(byte[] body)
        {
            using (var sha256 = SHA256.Create())
            {
                return ToHex(sha256.ComputeHash(body ?? Array.Empty<byte>()));
            }
        }

        private static string ToHex(byte[] bytes)
        {
            return BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
        }
    }
}
