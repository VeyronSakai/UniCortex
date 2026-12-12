using System;
using System.Collections.Generic;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of GET /audio-mixer.
    /// </summary>
    [Serializable]
    public class GetAudioMixerResponse
    {
        /// <summary>
        /// Every group, depth-first from the master group.
        /// </summary>
        public List<AudioMixerGroupEntry> groups;

        /// <summary>
        /// The snapshots. Values of groups and effects are listed in this order.
        /// </summary>
        public List<AudioMixerSnapshotEntry> snapshots;

        /// <summary>
        /// The exposed parameters.
        /// </summary>
        public List<AudioMixerExposedParameterEntry> exposedParameters;

        public GetAudioMixerResponse(List<AudioMixerGroupEntry> groups, List<AudioMixerSnapshotEntry> snapshots,
            List<AudioMixerExposedParameterEntry> exposedParameters)
        {
            this.groups = groups;
            this.snapshots = snapshots;
            this.exposedParameters = exposedParameters;
        }
    }
}
