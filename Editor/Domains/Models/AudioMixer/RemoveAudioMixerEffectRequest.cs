using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Request body of POST /audio-mixer/effect/remove.
    /// </summary>
    [Serializable]
    public class RemoveAudioMixerEffectRequest
    {
        /// <summary>
        /// Asset path of the mixer.
        /// </summary>
        public string assetPath;

        /// <summary>
        /// Path or name of the group the effect belongs to.
        /// </summary>
        public string group;

        /// <summary>
        /// Index of the effect in the group's effects. The Attenuation effect cannot be removed.
        /// </summary>
        public int effectIndex = -1;
    }
}
