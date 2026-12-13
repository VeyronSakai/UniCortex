namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// HTTP headers that the Editor's server and its clients exchange.
    /// </summary>
    public static class UniCortexHttpHeaders
    {
        /// <summary>
        /// Carries the token of the Editor session (see UnityServerConfig.token). Every request must send it.
        /// </summary>
        public const string Token = "X-UniCortex-Token";
    }
}
