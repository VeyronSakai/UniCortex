using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class AnimationCurveKeyInput
    {
        public float time;
        public float value;
        // Slope (value change per second) on the incoming (left) and outgoing (right) side of the key.
        // Only used when tangentMode is Free; other modes compute the tangents automatically.
        // ±float.MaxValue means an infinite slope (the value is held until the next key).
        public float inTangent;
        public float outTangent;

        /// <summary>
        /// One of AnimationTangentModes. Empty means Free.
        /// Applied to both sides of the key (left = in side, right = out side).
        /// </summary>
        public string tangentMode;
    }
}
