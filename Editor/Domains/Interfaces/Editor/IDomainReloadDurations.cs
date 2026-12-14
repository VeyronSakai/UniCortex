namespace UniCortex.Editor.Domains.Interfaces
{
    /// <summary>
    /// Durations of the domain reloads since the Editor started. Read on the main thread.
    /// </summary>
    internal interface IDomainReloadDurations
    {
        /// <summary>
        /// How long the last domain reload took, in milliseconds, or 0 when none has been measured.
        /// </summary>
        long LastMilliseconds { get; }

        /// <summary>
        /// The fastest domain reload since the Editor started, in milliseconds, or 0 when none has been measured.
        /// </summary>
        long FastestMilliseconds { get; }
    }
}
