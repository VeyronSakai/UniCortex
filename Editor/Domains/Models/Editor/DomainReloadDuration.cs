using System.Globalization;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Tells when a domain reload was slow and words the warning. Shared by the Editor (Console) and the clients
    /// (get_editor_status, reload_domain), so that both judge alike.
    /// Domain reloads were seen to get slower the longer one Editor session runs (from 0.5 s to about a minute over
    /// several hundred reloads), so a reload is compared with the fastest one since the Editor started, not with a
    /// fixed time: a large project can take long on every reload, and a restart would not help it.
    /// </summary>
    public static class DomainReloadDuration
    {
        /// <summary>
        /// A reload shorter than this is never called slow.
        /// </summary>
        public const long SlowMilliseconds = 10_000;

        /// <summary>
        /// How many times as long as the fastest reload a slow reload takes at least.
        /// </summary>
        public const long SlowRatio = 3;

        /// <summary>
        /// Whether the last reload was slow. 0 means not measured, which is never slow.
        /// </summary>
        public static bool IsSlow(long lastMilliseconds, long fastestMilliseconds)
        {
            return fastestMilliseconds > 0 && lastMilliseconds >= SlowMilliseconds &&
                   lastMilliseconds >= fastestMilliseconds * SlowRatio;
        }

        /// <summary>
        /// The warning about a slow reload, with a suggestion to restart the Editor.
        /// </summary>
        public static string FormatWarning(long lastMilliseconds, long fastestMilliseconds)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "The last domain reload took {0:0.0} s, {1:0} times as long as the fastest one since the Unity Editor " +
                "started ({2:0.0} s). Domain reloads can get slower the longer the Editor runs; restarting the Unity " +
                "Editor may make them fast again.",
                lastMilliseconds / 1000.0, (double)lastMilliseconds / fastestMilliseconds, fastestMilliseconds / 1000.0);
        }
    }
}
