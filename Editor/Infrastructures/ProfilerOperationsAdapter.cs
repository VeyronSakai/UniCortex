using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    internal sealed class ProfilerOperationsAdapter : IProfilerOperations
    {
        /// <summary>
        /// Index of the main thread in the Profiler's frame data.
        /// </summary>
        private const int MainThreadIndex = 0;

        /// <summary>
        /// The internal ProfilerWindow.SetRecordingEnabled, which its Record button calls. The window keeps its
        /// own recording state and writes it back to ProfilerDriver.enabled when it gets focus, restores the saved
        /// state when it opens, and stops recording when it closes. Setting ProfilerDriver.enabled alone would be
        /// undone by the window and leave its Record button out of step, so recording is switched through it.
        /// </summary>
        private static readonly MethodInfo s_setRecordingEnabled = typeof(ProfilerWindow).GetMethod(
            "SetRecordingEnabled", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(bool) },
            null);

        /// <summary>
        /// The internal ProfilerDriver.IsConnectionEditor: whether the Profiler records the Editor (Play Mode or
        /// Edit Mode) rather than a connected Player.
        /// </summary>
        private static readonly MethodInfo s_isConnectionEditor = typeof(ProfilerDriver).GetMethod(
            "IsConnectionEditor", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null,
            Type.EmptyTypes, null);

        /// <inheritdoc />
        public string StartRecording()
        {
            ThrowIfNotSupported();

            // Opening the window restores its saved recording state, so clear and start after it is open.
            EditorWindow.GetWindow<ProfilerWindow>(false, null, false);
            ProfilerDriver.ClearAllFrames();
            SetRecordingEnabled(true);

            // Without the method, assume the Editor, which is what the Profiler records unless a Player is connected.
            if (s_isConnectionEditor != null && !(bool)s_isConnectionEditor.Invoke(null, null))
            {
                return ProfilerTargets.Player;
            }

            return ProfilerDriver.profileEditor ? ProfilerTargets.EditMode : ProfilerTargets.PlayMode;
        }

        /// <inheritdoc />
        public void StopRecording()
        {
            ThrowIfNotSupported();

            // Without a window nothing writes the recording state back, so the driver is switched directly.
            ProfilerDriver.enabled = false;
            SetRecordingEnabled(false);
        }

        /// <inheritdoc />
        public string SaveRecordedFrames(string path)
        {
            if (ProfilerDriver.firstFrameIndex < 0)
            {
                throw new InvalidOperationException(ProfilerSummaryBuilder.NoFramesMessage);
            }

            // Path.Combine returns path itself when it is absolute.
            var projectRoot = Path.GetDirectoryName(Application.dataPath) ?? "";
            var fullPath = Path.GetFullPath(Path.Combine(projectRoot, path));
            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            ProfilerDriver.SaveProfile(fullPath);
            return fullPath;
        }

        /// <inheritdoc />
        public GetProfilerSummaryResponse GetSummary(int markerCount)
        {
            var builder = new ProfilerSummaryBuilder();
            var firstFrameIndex = ProfilerDriver.firstFrameIndex;
            if (firstFrameIndex >= 0)
            {
                var samples = new List<ProfilerMarkerSample>();
                var children = new List<int>();
                var pending = new Stack<int>();
                for (var frameIndex = firstFrameIndex; frameIndex <= ProfilerDriver.lastFrameIndex; frameIndex++)
                {
                    using (var view = ProfilerDriver.GetHierarchyFrameDataView(frameIndex, MainThreadIndex,
                               HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                               HierarchyFrameDataView.columnDontSort, false))
                    {
                        if (!view.valid)
                        {
                            continue;
                        }

                        samples.Clear();
                        var gcAllocBytes = CollectSamples(view, samples, children, pending);
                        builder.AddFrame(frameIndex, view.frameTimeMs, gcAllocBytes, samples);
                    }
                }
            }

            return builder.Build(markerCount, ProfilerDriver.enabled);
        }

        private static void ThrowIfNotSupported()
        {
            if (s_setRecordingEnabled == null)
            {
                throw new InvalidOperationException(
                    "ProfilerWindow.SetRecordingEnabled not found. This Unity version may not be supported.");
            }
        }

        /// <summary>
        /// Switches recording in every open Profiler window, so that none of them writes a stale state back.
        /// </summary>
        private static void SetRecordingEnabled(bool enabled)
        {
            foreach (var window in Resources.FindObjectsOfTypeAll<ProfilerWindow>())
            {
                s_setRecordingEnabled.Invoke(window, new object[] { enabled });
            }
        }

        /// <summary>
        /// Adds every item of the frame's hierarchy to samples and returns the frame's GC Alloc in bytes: the sum
        /// over the top-level items, because the column of an item includes its children.
        /// </summary>
        private static long CollectSamples(HierarchyFrameDataView view, List<ProfilerMarkerSample> samples,
            List<int> children, Stack<int> pending)
        {
            var gcAllocBytes = 0L;
            var rootId = view.GetRootItemID();
            pending.Push(rootId);
            while (pending.Count > 0)
            {
                var id = pending.Pop();
                view.GetItemChildren(id, children);
                foreach (var child in children)
                {
                    if (id == rootId)
                    {
                        gcAllocBytes += (long)view.GetItemColumnDataAsFloat(child,
                            HierarchyFrameDataView.columnGcMemory);
                    }

                    samples.Add(new ProfilerMarkerSample(view.GetItemName(child),
                        view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnSelfTime),
                        (int)view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnCalls)));
                    pending.Push(child);
                }
            }

            return gcAllocBytes;
        }
    }
}
