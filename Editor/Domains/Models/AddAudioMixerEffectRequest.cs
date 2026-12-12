using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Request body of POST /audio-mixer/effect/add.
    /// </summary>
    [Serializable]
    public class AddAudioMixerEffectRequest
    {
        /// <summary>
        /// Asset path of the mixer.
        /// </summary>
        public string assetPath;

        /// <summary>
        /// Path or name of the group to add the effect to.
        /// </summary>
        public string group;

        /// <summary>
        /// Effect type (e.g. "Lowpass", "SFX Reverb", "Send", "Receive", "Duck Volume").
        /// </summary>
        public string effect;

        /// <summary>
        /// Position to insert the effect at in the group's effects. -1 adds it at the end.
        /// </summary>
        public int index = -1;

        /// <summary>
        /// For a Send effect, path or name of the group whose Receive or Duck Volume effect it sends to.
        /// Empty leaves the Send unconnected.
        /// </summary>
        public string sendTargetGroup;

        /// <summary>
        /// For a Send effect, index of the effect it sends to in <see cref="sendTargetGroup"/>. -1 picks the only
        /// Receive or Duck Volume effect of that group.
        /// </summary>
        public int sendTargetEffectIndex = -1;
    }
}
