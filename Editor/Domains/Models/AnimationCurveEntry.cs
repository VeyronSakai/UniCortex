using System;
using System.Collections.Generic;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class AnimationCurveEntry
    {
        public string animatorRelativePath;
        public string componentType;
        public string assemblyName;
        public string propertyName;
        public List<AnimationCurveKeyEntry> keys;

        /// <summary>
        /// The number of keys of the curve, also when keys are left out.
        /// </summary>
        public int keyCount;

        public AnimationCurveEntry(string animatorRelativePath, string componentType, string assemblyName,
            string propertyName, List<AnimationCurveKeyEntry> keys, int keyCount)
        {
            this.animatorRelativePath = animatorRelativePath;
            this.componentType = componentType;
            this.assemblyName = assemblyName;
            this.propertyName = propertyName;
            this.keys = keys;
            this.keyCount = keyCount;
        }
    }
}
