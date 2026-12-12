using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /profiler/settings.
    /// </summary>
    [Serializable]
    public class SetProfilerSettingsResponse
    {
        /// <summary>
        /// Whether scripts are being reloaded to apply Deep Profile. The response is sent right before the domain
        /// reload starts, so the server is unavailable until it ends.
        /// </summary>
        public bool domainReloading;
    }
}
