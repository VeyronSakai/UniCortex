using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    /// <summary>
    /// Edits and plays the Timeline of a PlayableDirector, given by the instanceId of the director or of its
    /// GameObject. Track indices count the output tracks of the timeline.
    /// </summary>
    internal interface ITimelineOperations
    {
        CreateTimelineResponse CreateTimeline(string assetPath);
        void AddTrack(int instanceId, string trackType, string trackName);
        void RemoveTrack(int instanceId, int trackIndex);
        void BindTrack(int instanceId, int trackIndex, int targetInstanceId);
        void AddClip(int instanceId, int trackIndex, double start, double duration, string clipName);
        void RemoveClip(int instanceId, int trackIndex, int clipIndex);
        /// <summary>
        /// Reads the timeline of the director, or the TimelineAsset at assetPath when instanceId is 0. The Get
        /// methods below resolve the timeline the same way.
        /// </summary>
        GetTimelineTracksResponse GetTracks(int instanceId, string assetPath);
        GetTimelineTrackPropertiesResponse GetTrackProperties(int instanceId, string assetPath, int trackIndex);
        GetTimelineClipPropertiesResponse GetClipProperties(int instanceId, string assetPath, int trackIndex,
            int clipIndex);
        void ModifyClip(ModifyTimelineClipRequest request);
        void SetClipProperty(int instanceId, int trackIndex, int clipIndex, string propertyPath, string value);
        void SetTrackProperty(int instanceId, int trackIndex, string propertyPath, string value);
        void Play(int instanceId);
        void Stop(int instanceId);
        /// <summary>
        /// Shows the timeline at time. In Edit Mode this drives the Timeline window preview, so that the animated
        /// values are not written into the scene.
        /// </summary>
        void Evaluate(int instanceId, double time);
    }
}
