using System;

namespace UniCortex.Editor.Domains.Interfaces
{
    /// <summary>
    /// Abstraction over UnityEngine.LowLevel.PlayerLoop.
    /// TPhase is a player loop phase type (e.g. UnityEngine.PlayerLoop.PostLateUpdate), and TSystem is the type
    /// that identifies the inserted system.
    /// </summary>
    internal interface IPlayerLoop
    {
        /// <summary>
        /// True when the TPhase phase has a system of TSystem that calls the given function.
        /// </summary>
        bool Contains<TPhase, TSystem>(Action update);

        /// <summary>
        /// Adds a system of TSystem that calls the given function to the end of the TPhase phase.
        /// A system of TSystem that is already there is replaced.
        /// </summary>
        void Insert<TPhase, TSystem>(Action update);
    }
}
