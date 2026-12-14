using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Request body of POST /audio-mixer/parameter/unexpose.
    /// </summary>
    [Serializable]
    public class UnexposeAudioMixerParameterRequest
    {
        /// <summary>
        /// Asset path of the mixer.
        /// </summary>
        public string assetPath;

        /// <summary>
        /// Name of the exposed parameter to unexpose.
        /// </summary>
        public string exposedName;
    }
}
