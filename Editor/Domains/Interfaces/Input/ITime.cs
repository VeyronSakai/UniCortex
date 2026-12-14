namespace UniCortex.Editor.Domains.Interfaces
{
    /// <summary>
    /// Abstraction over UnityEngine.Time.
    /// </summary>
    internal interface ITime
    {
        /// <summary>
        /// Time at the beginning of the current frame in seconds, not affected by Time.timeScale.
        /// </summary>
        double UnscaledTime { get; }
    }
}
