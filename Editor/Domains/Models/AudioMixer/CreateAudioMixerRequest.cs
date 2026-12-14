using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Request body of POST /audio-mixer/create.
    /// </summary>
    [Serializable]
    public class CreateAudioMixerRequest
    {
        /// <summary>
        /// Asset path of the new mixer, ending with ".mixer". Missing folders under Assets/ are created.
        /// </summary>
        public string assetPath;
    }
}
