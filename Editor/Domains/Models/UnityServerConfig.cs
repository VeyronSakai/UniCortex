#nullable enable

using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// The contents of Library/UniCortex/config.json, which tells clients how to reach the Editor's server.
    /// </summary>
    [Serializable]
    public class UnityServerConfig
    {
        /// <summary>
        /// The server's URL, e.g. "http://localhost:54321".
        /// </summary>
        public string serverUrl;

        /// <summary>
        /// The token that every request sends in the X-UniCortex-Token header. It changes when the Editor restarts.
        /// </summary>
        public string token;

        public UnityServerConfig(string serverUrl, string token)
        {
            this.serverUrl = serverUrl;
            this.token = token;
        }
    }
}
