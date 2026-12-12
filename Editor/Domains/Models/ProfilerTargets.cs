namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// What the Profiler records, as selected in the target dropdown of the Profiler window.
    /// </summary>
    public static class ProfilerTargets
    {
        /// <summary>
        /// The Editor's player loop in Play Mode. Editor-only work is grouped under the EditorLoop marker.
        /// </summary>
        public const string PlayMode = "PlayMode";

        /// <summary>
        /// The Editor itself, including Editor-only work.
        /// </summary>
        public const string EditMode = "EditMode";

        /// <summary>
        /// A Player connected to the Profiler (e.g. a development build on a device).
        /// </summary>
        public const string Player = "Player";
    }
}
