using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class GetAnimationCurvesRequest
    {
        public string assetPath;

        /// <summary>
        /// Returns only the curves of this path ("" for the GameObject with the Animator). Null returns every path.
        /// </summary>
        public string? animatorRelativePath;

        /// <summary>
        /// Returns only the curves of this property, e.g. "m_LocalPosition.x". Null returns every property.
        /// </summary>
        public string? propertyName;

        /// <summary>
        /// Whether to list the keys of each curve. Null lists them.
        /// </summary>
        public bool? includeKeys;
    }
}
