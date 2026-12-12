namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// One item of a frame's CPU hierarchy on the main thread.
    /// </summary>
    internal readonly struct ProfilerMarkerSample
    {
        /// <summary>
        /// Marker name.
        /// </summary>
        public readonly string Name;

        /// <summary>
        /// Self time of the item, in milliseconds.
        /// </summary>
        public readonly float SelfTimeMs;

        /// <summary>
        /// Number of calls of the item.
        /// </summary>
        public readonly int Calls;

        public ProfilerMarkerSample(string name, float selfTimeMs, int calls)
        {
            Name = name;
            SelfTimeMs = selfTimeMs;
            Calls = calls;
        }
    }
}
