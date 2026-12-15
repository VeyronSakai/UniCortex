#if UNICORTEX_RECORDER
using System.Linq;
using UnityEditor.Recorder;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Releases the Recorder's global settings after use. RecorderControllerSettings.GetGlobalSettings() reads
    /// Library/Recorder/recorder.pref into new objects on every call, and nothing destroys them: each call that is not
    /// released leaves a RecorderControllerSettings and the recorders it holds in the Editor until it quits.
    /// </summary>
    internal static class GlobalRecorderSettings
    {
        /// <summary>
        /// Destroys settings returned by RecorderControllerSettings.GetGlobalSettings() and the recorders they hold.
        /// Changes that must last have to be saved first; the Recorder's AddRecorderSettings and RemoveRecorder save
        /// them. Does nothing for null or already destroyed settings.
        /// </summary>
        public static void Release(RecorderControllerSettings settings)
        {
            if (settings == null)
            {
                return;
            }

            foreach (var recorder in settings.RecorderSettings.ToArray())
            {
                Object.DestroyImmediate(recorder);
            }

            Object.DestroyImmediate(settings);
        }
    }
}
#endif
