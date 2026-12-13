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
        /// The server's URL, e.g. "http://127.0.0.1:54321".
        /// </summary>
        public string serverUrl;

        /// <summary>
        /// The key of the signatures of every request and response (see UniCortexSignature); it is never sent. It
        /// changes every time the server starts, which includes every domain reload.
        /// </summary>
        public string token;

        public UnityServerConfig(string serverUrl, string token)
        {
            this.serverUrl = serverUrl;
            this.token = token;
        }
    }
}
