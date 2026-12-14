using System;
using System.Globalization;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEditor;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Measures each domain reload, from AssemblyReloadEvents.beforeAssemblyReload in the old domain to the first
    /// EditorApplication.update in the new one, which comes after every step of the reload (including the ones after
    /// [InitializeOnLoad], which grew most when reloads got slow). The times are kept in SessionState, which lasts
    /// until the Editor quits, and a slow reload is reported in the Console.
    /// </summary>
    internal sealed class DomainReloadTimer : IDomainReloadDurations
    {
        private readonly string _startedAtKey;
        private readonly string _lastKey;
        private readonly string _fastestKey;
        private readonly Func<DateTime> _utcNow;
        private bool _measured;

        /// <summary>
        /// The keys are made from the prefix, so that tests can use their own keys without touching the Editor's
        /// measurements.
        /// </summary>
        public DomainReloadTimer(string keyPrefix, Func<DateTime> utcNow)
        {
            _startedAtKey = keyPrefix + ".StartedAtTicks";
            _lastKey = keyPrefix + ".LastMilliseconds";
            _fastestKey = keyPrefix + ".FastestMilliseconds";
            _utcNow = utcNow;
        }

        public long LastMilliseconds => GetLong(_lastKey);

        public long FastestMilliseconds => GetLong(_fastestKey);

        /// <summary>
        /// Registered to AssemblyReloadEvents.beforeAssemblyReload: the reload starts.
        /// </summary>
        public void OnBeforeAssemblyReload()
        {
            SetLong(_startedAtKey, _utcNow().Ticks);
        }

        /// <summary>
        /// Registered to EditorApplication.update before MainThreadDispatcher.OnUpdate, so that requests answered in
        /// the first update of the domain already see this reload. Only the first call measures.
        /// </summary>
        public void OnUpdate()
        {
            if (_measured)
            {
                return;
            }

            _measured = true;

            // No start time when the Editor has just started: there was no reload to measure.
            var startedAtTicks = GetLong(_startedAtKey);
            if (startedAtTicks == 0)
            {
                return;
            }

            SessionState.EraseString(_startedAtKey);
            var last = (long)(_utcNow() - new DateTime(startedAtTicks, DateTimeKind.Utc)).TotalMilliseconds;
            var fastest = FastestMilliseconds;
            if (fastest == 0 || last < fastest)
            {
                fastest = last;
            }

            SetLong(_lastKey, last);
            SetLong(_fastestKey, fastest);

            if (DomainReloadDuration.IsSlow(last, fastest))
            {
                Debug.LogWarning("[UniCortex] " + DomainReloadDuration.FormatWarning(last, fastest));
            }
        }

        /// <summary>
        /// Erases the times kept in SessionState.
        /// </summary>
        public void Clear()
        {
            SessionState.EraseString(_startedAtKey);
            SessionState.EraseString(_lastKey);
            SessionState.EraseString(_fastestKey);
        }

        // Kept as strings: SessionState has no long, and its int would overflow for the ticks.
        private static long GetLong(string key)
        {
            return long.TryParse(SessionState.GetString(key, ""), NumberStyles.Integer, CultureInfo.InvariantCulture,
                out var value)
                ? value
                : 0;
        }

        private static void SetLong(string key, long value)
        {
            SessionState.SetString(key, value.ToString(CultureInfo.InvariantCulture));
        }
    }
}
