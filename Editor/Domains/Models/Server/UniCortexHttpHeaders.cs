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
    }
}
