using System.Collections.Generic;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    internal interface IAnimationClipOperations
    {
        CreateAnimationClipResponse Create(string assetPath, bool loop, float frameRate);
        /// <summary>
        /// Returns the clip settings and its float curves, only those of animatorRelativePath and propertyName when
        /// they are not null, with their keys when includeKeys is true.
        /// </summary>
        GetAnimationCurvesResponse GetCurves(string assetPath, string animatorRelativePath, string propertyName,
            bool includeKeys);


        void SetCurve(string assetPath, string animatorRelativePath, string componentType, string assemblyName,
            string propertyName, List<AnimationCurveKeyInput> keys);

        void RemoveCurve(string assetPath, string animatorRelativePath, string componentType, string assemblyName,
            string propertyName);
    }
}
