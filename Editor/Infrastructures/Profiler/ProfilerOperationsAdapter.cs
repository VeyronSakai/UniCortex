using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Unity.Profiling.Editor;
using Unity.Profiling.LowLevel;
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
        /// Marker of managed allocations. Its first metadata is the size allocated.
        /// </summary>
        private const string GcAllocMarkerName = "GC.Alloc";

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

        /// <summary>
        /// The internal ProfilerWindow.GetProfilerModules: the modules of a window. Modules belong to a window, and
        /// no public API lists or activates them.
        /// </summary>
        private static readonly MethodInfo s_getProfilerModules = typeof(ProfilerWindow).GetMethod(
            "GetProfilerModules", BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);

        /// <summary>
        /// The internal ProfilerWindow.GetProfilerModuleActiveState.
        /// </summary>
        private static readonly MethodInfo s_getProfilerModuleActiveState = typeof(ProfilerWindow).GetMethod(
            "GetProfilerModuleActiveState", BindingFlags.Instance | BindingFlags.NonPublic, null,
            new[] { typeof(ProfilerModule) }, null);

        /// <summary>
        /// The internal ProfilerWindow.SetProfilerModuleActiveState, which does what the module's checkbox in the
        /// Profiler Modules menu does: starts or stops collecting its data and saves the state in the preferences.
        /// </summary>
        private static readonly MethodInfo s_setProfilerModuleActiveState = typeof(ProfilerWindow).GetMethod(
            "SetProfilerModuleActiveState", BindingFlags.Instance | BindingFlags.NonPublic, null,
            new[] { typeof(ProfilerModule), typeof(bool) }, null);

        /// <summary>
        /// The private ProfilerWindow.SetCallstackRecordMode, which the Call Stacks toggle calls. The window shows
        /// its own copy of the mode, read from ProfilerDriver.memoryRecordMode only when it opens, so the mode is
        /// also set through it to keep the toggle in step. The driver alone decides what is recorded, so it is
        /// skipped when missing.
        /// </summary>
        private static readonly MethodInfo s_setCallstackRecordMode = typeof(ProfilerWindow).GetMethod(
            "SetCallstackRecordMode", BindingFlags.Instance | BindingFlags.NonPublic, null,
            new[] { typeof(ProfilerMemoryRecordMode) }, null);

        /// <summary>
        /// The private ProfilerWindow.m_CallstackRecordMode: the kinds checked in the Call Stacks menu, which the
        /// window records again when the toggle is turned on.
        /// </summary>
        private static readonly FieldInfo s_callstackRecordModeField = typeof(ProfilerWindow).GetField(
            "m_CallstackRecordMode", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// Frame number that native methods of a call stack are resolved with, between spaces and a line break
        /// (e.g. " #0 MemoryManager::Allocate(...)\n").
        /// </summary>
        private static readonly Regex s_nativeFrameNumber = new Regex(@"^#\d+\s+");

        private static readonly (string Name, ProfilerMemoryRecordMode Mode)[] s_callStackKinds =
        {
            (ProfilerCallStackKinds.GCAlloc, ProfilerMemoryRecordMode.GCAlloc),
            (ProfilerCallStackKinds.UnsafeUtilityMalloc, ProfilerMemoryRecordMode.UnsafeUtilityMalloc),
            (ProfilerCallStackKinds.JobHandleComplete, ProfilerMemoryRecordMode.JobHandleComplete),
            (ProfilerCallStackKinds.NativeAlloc, ProfilerMemoryRecordMode.NativeAlloc)
        };

        /// <inheritdoc />
        public string StartRecording()
        {
            RequireMember(s_setRecordingEnabled, "ProfilerWindow.SetRecordingEnabled");

            // Opening the window restores its saved recording state, so clear and start after it is open.
            OpenWindow();
            ProfilerDriver.ClearAllFrames();
            SetRecordingEnabled(true);
            return GetTarget();
        }

        /// <inheritdoc />
        public void StopRecording()
        {
            RequireMember(s_setRecordingEnabled, "ProfilerWindow.SetRecordingEnabled");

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
        public GetProfilerSummaryResponse GetSummary(int markerCount, string threadName,
            IReadOnlyList<string> counterNames, int callStackCount)
        {
            var firstFrameIndex = ProfilerDriver.firstFrameIndex;
            var lastFrameIndex = ProfilerDriver.lastFrameIndex;
            var scan = new SummaryScan(threadName, counterNames, callStackCount > 0);
            if (firstFrameIndex >= 0)
            {
                for (var frameIndex = firstFrameIndex; frameIndex <= lastFrameIndex; frameIndex++)
                {
                    scan.AddFrame(frameIndex);
                }
            }

            if (!scan.HasFrames)
            {
                throw new InvalidOperationException(ProfilerSummaryBuilder.NoFramesMessage);
            }

            // Checked after all the frames, so that a name recorded in any of them is accepted.
            if (!scan.FoundThread)
            {
                throw new ArgumentException(
                    $"Thread '{threadName}' is not recorded. Recorded threads: " +
                    $"{string.Join(", ", GetThreadNames(lastFrameIndex))}.");
            }

            var missingCounters = counterNames.Where(name => !scan.Builder.HasCounter(name)).ToArray();
            if (missingCounters.Length > 0)
            {
                throw new ArgumentException(
                    $"Counters not recorded: {string.Join(", ", missingCounters.Select(name => $"'{name}'"))}. " +
                    $"Recorded counters: {string.Join(", ", GetCounterNames(lastFrameIndex))}.");
            }

            return scan.Builder.Build(markerCount, counterNames, callStackCount, threadName, ProfilerDriver.enabled);
        }

        /// <inheritdoc />
        public GetProfilerSettingsResponse GetSettings()
        {
            RequireModuleMembers();

            var window = OpenWindow();
            var modules = GetModules(window)
                .Select(module => new ProfilerModuleEntry
                {
                    name = module.DisplayName,
                    active = (bool)s_getProfilerModuleActiveState.Invoke(window, new object[] { module })
                })
                .ToArray();
            var memoryRecordMode = ProfilerDriver.memoryRecordMode;
            return new GetProfilerSettingsResponse
            {
                isRecording = ProfilerDriver.enabled,
                target = GetTarget(),
                deepProfiling = ProfilerDriver.deepProfiling,
                callStacks = s_callStackKinds
                    .Where(kind => (memoryRecordMode & kind.Mode) != 0)
                    .Select(kind => kind.Name)
                    .ToArray(),
                modules = modules
            };
        }

        /// <inheritdoc />
        public bool ApplySettings(bool? deepProfiling, IReadOnlyList<string> callStacks,
            IReadOnlyList<string> activateModules, IReadOnlyList<string> deactivateModules)
        {
            // Check everything before changing anything, so that a rejected value leaves the settings as they are.
            var memoryRecordMode =
                callStacks == null ? (ProfilerMemoryRecordMode?)null : ToMemoryRecordMode(callStacks);

            var moduleNames = (activateModules ?? Array.Empty<string>())
                .Concat(deactivateModules ?? Array.Empty<string>())
                .ToArray();
            if (moduleNames.Length > 0)
            {
                RequireModuleMembers();
                var knownNames = GetModules(OpenWindow()).Select(module => module.DisplayName).ToArray();
                foreach (var name in moduleNames)
                {
                    if (!knownNames.Contains(name))
                    {
                        throw new ArgumentException(
                            $"Profiler module not found: '{name}'. Modules: {string.Join(", ", knownNames)}.");
                    }
                }
            }

            var isEditor = IsConnectionEditor();
            var changesDeepProfiling = deepProfiling.HasValue && deepProfiling.Value != ProfilerDriver.deepProfiling;

            // Scripts must be reloaded, which the Profiler window asks for with a dialog in Play Mode.
            if (changesDeepProfiling && isEditor && EditorApplication.isPlaying)
            {
                throw new InvalidOperationException(
                    "Deep Profile cannot be changed in Play Mode, since scripts must be reloaded. " +
                    "Exit Play Mode first.");
            }

            if (moduleNames.Length > 0)
            {
                foreach (var window in Resources.FindObjectsOfTypeAll<ProfilerWindow>())
                {
                    var modules = GetModules(window);
                    SetModulesActive(window, modules, activateModules, true);
                    SetModulesActive(window, modules, deactivateModules, false);
                }
            }

            if (memoryRecordMode.HasValue)
            {
                SetMemoryRecordMode(memoryRecordMode.Value);
            }

            if (!changesDeepProfiling)
            {
                return false;
            }

            ProfilerDriver.deepProfiling = deepProfiling.Value;

            // The Editor instruments scripts for Deep Profile only when they are loaded; a Player applies it at once.
            return isEditor;
        }

        private static void RequireMember(MemberInfo member, string name)
        {
            if (member == null)
            {
                throw new InvalidOperationException(
                    $"{name} not found. This Unity version may not be supported.");
            }
        }

        private static void RequireModuleMembers()
        {
            RequireMember(s_getProfilerModules, "ProfilerWindow.GetProfilerModules");
            RequireMember(s_getProfilerModuleActiveState, "ProfilerWindow.GetProfilerModuleActiveState");
            RequireMember(s_setProfilerModuleActiveState, "ProfilerWindow.SetProfilerModuleActiveState");
        }

        /// <summary>
        /// Returns the open Profiler window, opening one without focusing it when none is open.
        /// </summary>
        private static ProfilerWindow OpenWindow()
        {
            return EditorWindow.GetWindow<ProfilerWindow>(false, null, false);
        }

        private static ProfilerModule[] GetModules(ProfilerWindow window)
        {
            return (ProfilerModule[])s_getProfilerModules.Invoke(window, null) ?? Array.Empty<ProfilerModule>();
        }

        private static void SetModulesActive(ProfilerWindow window, ProfilerModule[] modules,
            IReadOnlyList<string> names, bool active)
        {
            if (names == null)
            {
                return;
            }

            // A window can lack a module of another window, such as one added later.
            for (var i = 0; i < modules.Length; i++)
            {
                var module = modules[i];
                if (names.Contains(module.DisplayName))
                {
                    s_setProfilerModuleActiveState.Invoke(window, new object[] { module, active });
                }
            }
        }

        private static ProfilerMemoryRecordMode ToMemoryRecordMode(IReadOnlyList<string> callStacks)
        {
            var mode = ProfilerMemoryRecordMode.None;

            // By index: foreach over the interface would allocate an enumerator.
            for (var i = 0; i < callStacks.Count; i++)
            {
                var name = callStacks[i];
                var index = Array.FindIndex(s_callStackKinds, kind => kind.Name == name);
                if (index < 0)
                {
                    throw new ArgumentException(
                        $"Unknown call stack kind: '{name}'. Kinds: {string.Join(", ", ProfilerCallStackKinds.All)}.");
                }

                mode |= s_callStackKinds[index].Mode;
            }

            return mode;
        }

        private static void SetMemoryRecordMode(ProfilerMemoryRecordMode mode)
        {
            ProfilerDriver.memoryRecordMode = mode;
            foreach (var window in Resources.FindObjectsOfTypeAll<ProfilerWindow>())
            {
                // Kept as it is when turning off, as the toggle does, so that turning on again records the same.
                if (mode != ProfilerMemoryRecordMode.None)
                {
                    s_callstackRecordModeField?.SetValue(window, mode);
                }

                s_setCallstackRecordMode?.Invoke(window, new object[] { mode });
            }
        }

        private static bool IsConnectionEditor()
        {
            // Without the method, assume the Editor, which is what the Profiler records unless a Player is connected.
            return s_isConnectionEditor == null || (bool)s_isConnectionEditor.Invoke(null, null);
        }

        /// <summary>
        /// Returns what the Profiler records, a <see cref="ProfilerTargets"/> value.
        /// </summary>
        private static string GetTarget()
        {
            if (!IsConnectionEditor())
            {
                return ProfilerTargets.Player;
            }

            return ProfilerDriver.profileEditor ? ProfilerTargets.EditMode : ProfilerTargets.PlayMode;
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
        /// Name a thread is given by in the summary: its name, prefixed with its group and a dot when it has one.
        /// Names alone repeat across groups (e.g. "Worker 0" in "Job" and "Background Job").
        /// </summary>
        private static string GetThreadName(FrameDataView view)
        {
            return string.IsNullOrEmpty(view.threadGroupName)
                ? view.threadName
                : $"{view.threadGroupName}.{view.threadName}";
        }

        /// <summary>
        /// Names of the threads recorded in a frame, for the error when a thread is not found.
        /// </summary>
        private static IEnumerable<string> GetThreadNames(int frameIndex)
        {
            var names = new List<string>();
            for (var threadIndex = 0;; threadIndex++)
            {
                using (var view = ProfilerDriver.GetRawFrameDataView(frameIndex, threadIndex))
                {
                    if (!view.valid)
                    {
                        break;
                    }

                    names.Add(GetThreadName(view));
                }
            }

            return names.Distinct();
        }

        /// <summary>
        /// Names of the counters with a value in a frame, for the error when a counter is not found.
        /// </summary>
        private static IEnumerable<string> GetCounterNames(int frameIndex)
        {
            using (var view = ProfilerDriver.GetRawFrameDataView(frameIndex, MainThreadIndex))
            {
                if (!view.valid)
                {
                    return Array.Empty<string>();
                }

                var markers = new List<FrameDataView.MarkerInfo>();
                view.GetMarkers(markers);
                return markers
                    .Where(marker => (marker.flags & MarkerFlags.Counter) != 0 && view.HasCounterValue(marker.id))
                    .Select(marker => marker.name)
                    .Distinct()
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray();
            }
        }

        /// <summary>
        /// Reads the frames into a <see cref="ProfilerSummaryBuilder"/>, reusing its buffers across frames.
        /// </summary>
        private sealed class SummaryScan
        {
            public readonly ProfilerSummaryBuilder Builder = new ProfilerSummaryBuilder();

            private readonly string _threadName;
            private readonly IReadOnlyList<string> _counterNames;
            private readonly bool _collectsCallStacks;

            private readonly Dictionary<string, string> _counterUnits = new Dictionary<string, string>();

            /// <summary>
            /// Methods resolved from call stack addresses; null for an address that could not be resolved.
            /// </summary>
            private readonly Dictionary<ulong, ProfilerStackFrame> _methods =
                new Dictionary<ulong, ProfilerStackFrame>();

            private readonly List<int> _threadIndices = new List<int>();
            private readonly List<ProfilerMarkerSample> _samples = new List<ProfilerMarkerSample>();
            private readonly List<int> _children = new List<int>();
            private readonly Stack<int> _pending = new Stack<int>();
            private readonly List<ulong> _addresses = new List<ulong>();
            private readonly List<ProfilerStackFrame> _frames = new List<ProfilerStackFrame>();

            public SummaryScan(string threadName, IReadOnlyList<string> counterNames, bool collectsCallStacks)
            {
                _threadName = threadName;
                _counterNames = counterNames;
                _collectsCallStacks = collectsCallStacks;
            }

            /// <summary>
            /// Whether a frame was added.
            /// </summary>
            public bool HasFrames { get; private set; }

            /// <summary>
            /// Whether the thread was found in a frame.
            /// </summary>
            public bool FoundThread { get; private set; }

            public void AddFrame(int frameIndex)
            {
                using (var mainThread = ProfilerDriver.GetRawFrameDataView(frameIndex, MainThreadIndex))
                {
                    if (!mainThread.valid)
                    {
                        return;
                    }

                    HasFrames = true;
                    AddCounterValues(mainThread, frameIndex);
                    FindThreads(frameIndex);
                    FoundThread |= _threadIndices.Count > 0;

                    _samples.Clear();
                    var gcAllocBytes = 0L;
                    foreach (var threadIndex in _threadIndices)
                    {
                        gcAllocBytes += AddSamples(frameIndex, threadIndex);
                        if (!_collectsCallStacks)
                        {
                            continue;
                        }

                        if (threadIndex == MainThreadIndex)
                        {
                            AddCallStacks(mainThread);
                            continue;
                        }

                        using (var thread = ProfilerDriver.GetRawFrameDataView(frameIndex, threadIndex))
                        {
                            AddCallStacks(thread);
                        }
                    }

                    // The frame time is of the whole frame, so it is read from the main thread, as the CPU Usage
                    // module shows it. Other threads report slightly different values.
                    Builder.AddFrame(frameIndex, mainThread.frameTimeMs, gcAllocBytes, _samples);
                }
            }

            private void AddCounterValues(RawFrameDataView mainThread, int frameIndex)
            {
                // By index: foreach over the interface would allocate an enumerator for every frame.
                for (var i = 0; i < _counterNames.Count; i++)
                {
                    var name = _counterNames[i];
                    var markerId = mainThread.GetMarkerId(name);
                    if (markerId == FrameDataView.invalidMarkerId || !mainThread.HasCounterValue(markerId))
                    {
                        continue;
                    }

                    if (!_counterUnits.TryGetValue(name, out var unit))
                    {
                        var metadata = mainThread.GetMarkerMetadataInfo(markerId);
                        unit = metadata != null && metadata.Length > 0 ? metadata[0].unit.ToString() : "Undefined";
                        _counterUnits.Add(name, unit);
                    }

                    // The value is converted to double whatever type the counter has.
                    Builder.AddCounterValue(name, unit, frameIndex, mainThread.GetCounterValueAsDouble(markerId));
                }
            }

            /// <summary>
            /// Finds the threads named _threadName in a frame. Thread indices change from frame to frame.
            /// </summary>
            private void FindThreads(int frameIndex)
            {
                _threadIndices.Clear();
                if (_threadName == GetProfilerSummaryRequest.MainThreadName)
                {
                    _threadIndices.Add(MainThreadIndex);
                    return;
                }

                for (var threadIndex = 0;; threadIndex++)
                {
                    using (var view = ProfilerDriver.GetRawFrameDataView(frameIndex, threadIndex))
                    {
                        if (!view.valid)
                        {
                            return;
                        }

                        if (GetThreadName(view) == _threadName)
                        {
                            _threadIndices.Add(threadIndex);
                        }
                    }
                }
            }

            /// <summary>
            /// Adds every item of the thread's hierarchy to _samples and returns the thread's GC Alloc in bytes: the
            /// sum over the top-level items, because the column of an item includes its children.
            /// </summary>
            private long AddSamples(int frameIndex, int threadIndex)
            {
                using (var view = ProfilerDriver.GetHierarchyFrameDataView(frameIndex, threadIndex,
                           HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                           HierarchyFrameDataView.columnDontSort, false))
                {
                    if (!view.valid)
                    {
                        return 0;
                    }

                    var gcAllocBytes = 0L;
                    var rootId = view.GetRootItemID();
                    _pending.Push(rootId);
                    while (_pending.Count > 0)
                    {
                        var id = _pending.Pop();
                        view.GetItemChildren(id, _children);
                        foreach (var child in _children)
                        {
                            if (id == rootId)
                            {
                                gcAllocBytes += (long)view.GetItemColumnDataAsFloat(child,
                                    HierarchyFrameDataView.columnGcMemory);
                            }

                            _samples.Add(new ProfilerMarkerSample(view.GetItemName(child),
                                view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnSelfTime),
                                (int)view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnCalls)));
                            _pending.Push(child);
                        }
                    }

                    return gcAllocBytes;
                }
            }

            /// <summary>
            /// Adds the samples of a thread that were recorded with a call stack (Call Stacks in the CPU Usage
            /// module). Every sample is checked, since any marker can be recorded with one.
            /// </summary>
            private void AddCallStacks(RawFrameDataView view)
            {
                if (!view.valid)
                {
                    return;
                }

                for (var sampleIndex = 0; sampleIndex < view.sampleCount; sampleIndex++)
                {
                    view.GetSampleCallstack(sampleIndex, _addresses);
                    if (_addresses.Count == 0)
                    {
                        continue;
                    }

                    _frames.Clear();
                    foreach (var address in _addresses)
                    {
                        var frame = ResolveMethod(view, address);
                        if (frame != null)
                        {
                            _frames.Add(frame);
                        }
                    }

                    var marker = view.GetSampleName(sampleIndex);
                    var bytes = marker == GcAllocMarkerName && view.GetSampleMetadataCount(sampleIndex) > 0
                        ? view.GetSampleMetadataAsLong(sampleIndex, 0)
                        : 0;
                    Builder.AddCallStackSample(marker, _frames, bytes);
                }
            }

            private ProfilerStackFrame ResolveMethod(FrameDataView view, ulong address)
            {
                if (_methods.TryGetValue(address, out var frame))
                {
                    return frame;
                }

                var method = view.ResolveMethodInfo(address);
                var methodName = s_nativeFrameNumber.Replace((method.methodName ?? "").Trim(), "");
                frame = methodName.Length == 0
                    ? null
                    : new ProfilerStackFrame
                    {
                        method = methodName,
                        file = method.sourceFileName ?? "",
                        line = (int)method.sourceFileLine
                    };
                _methods.Add(address, frame);
                return frame;
            }
        }
    }
}
