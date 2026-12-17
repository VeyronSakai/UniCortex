namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// HTTP headers that the Editor's server and its clients exchange.
    /// </summary>
    public static class UniCortexHttpHeaders
    {
        /// <summary>
        /// Carries a new random value for every attempt of a request (see UniCortexSignature.CreateNonce). Every
        /// request must send it, and the server accepts each value once.
        /// </summary>
        public const string Nonce = "X-UniCortex-Nonce";

        /// <summary>
        /// Carries the signature of a request (UniCortexSignature.SignRequest), which every request must send, and of
        /// the response to it (UniCortexSignature.SignResponse), which clients check before they trust the response.
        /// </summary>
        public const string Signature = "X-UniCortex-Signature";

        /// <summary>
        /// Carries the SHA-256 of a request's body (UniCortexSignature.HashBody), which every request must send. The
        /// request's signature covers this value, so the server can check the signature before it reads the body.
        /// </summary>
        // The signature is an HMAC over a text that includes the hash of the body. The nonce and the signature alone
        // do not tell the server that hash, so without this header it would have to read the body before it could
        // check the signature.
        public const string ContentSha256 = "X-UniCortex-Content-SHA256";
    }
}
