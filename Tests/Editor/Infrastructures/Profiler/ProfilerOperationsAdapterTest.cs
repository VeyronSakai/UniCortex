using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Infrastructures;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace UniCortex.Editor.Tests.Infrastructures
{
    /// <summary>
    /// Runs against the real Profiler. Frames are only recorded while the Editor loop runs, which a synchronous
    /// test does not let happen, so summaries of recorded frames are tested in the Core tests instead.
    /// </summary>
    [TestFixture]
    internal sealed class ProfilerOperationsAdapterTest
    {
        private const BindingFlags NonPublicInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        private ProfilerOperationsAdapter _adapter;
        private bool _windowWasOpen;
        private bool _wasRecording;

        /// <summary>
        /// Settings to restore after the test, set by tests that change them.
        /// </summary>
        private GetProfilerSettingsResponse _settingsToRestore;

        [SetUp]
        public void SetUp()
        {
            _adapter = new ProfilerOperationsAdapter();
            _windowWasOpen = Resources.FindObjectsOfTypeAll<ProfilerWindow>().Length > 0;
            _wasRecording = ProfilerDriver.enabled;
            _settingsToRestore = null;
        }

        [TearDown]
        public void TearDown()
        {
            if (_settingsToRestore != null)
            {
                _adapter.ApplySettings(null, _settingsToRestore.callStacks,
                    _settingsToRestore.modules.Where(m => m.active).Select(m => m.name).ToArray(),
                    _settingsToRestore.modules.Where(m => !m.active).Select(m => m.name).ToArray());
            }

            _adapter.StopRecording();
            if (!_windowWasOpen)
            {
                foreach (var window in Resources.FindObjectsOfTypeAll<ProfilerWindow>())
                {
                    window.Close();
                }
            }

            if (_wasRecording)
            {
                SetWindowsRecording(true);
                ProfilerDriver.enabled = true;
            }
        }

        [Test]
        public void StartRecording_RecordsThroughEveryProfilerWindow()
        {
            // Act
            _adapter.StartRecording();

            // Assert
            var windows = Resources.FindObjectsOfTypeAll<ProfilerWindow>();
            Assert.IsNotEmpty(windows);
            Assert.IsTrue(ProfilerDriver.enabled);
            foreach (var window in windows)
            {
                Assert.IsTrue(IsWindowRecording(window));
            }
        }

        [Test]
        public void StartRecording_ThenWindowGetsFocus_KeepsRecording()
        {
            // Arrange
            _adapter.StartRecording();

            // Act
            // The window writes its own recording state back to ProfilerDriver.enabled when it gets focus.
            var onFocus = typeof(ProfilerWindow).GetMethod("OnFocus", NonPublicInstance);
            Assert.IsNotNull(onFocus);
            foreach (var window in Resources.FindObjectsOfTypeAll<ProfilerWindow>())
            {
                onFocus.Invoke(window, null);
            }

            // Assert
            Assert.IsTrue(ProfilerDriver.enabled);
        }

        [Test]
        public void StopRecording_StopsEveryProfilerWindowAndTheDriver()
        {
            // Arrange
            _adapter.StartRecording();

            // Act
            _adapter.StopRecording();

            // Assert
            Assert.IsFalse(ProfilerDriver.enabled);
            foreach (var window in Resources.FindObjectsOfTypeAll<ProfilerWindow>())
            {
                Assert.IsFalse(IsWindowRecording(window));
            }
        }

        [Test]
        public void GetSummary_WithoutFrames_Throws()
        {
            // Arrange
            ProfilerDriver.ClearAllFrames();

            // Act
            var ex = Assert.Throws<InvalidOperationException>(() =>
                _adapter.GetSummary(10, GetProfilerSummaryRequest.MainThreadName, Array.Empty<string>(), 10));

            // Assert
            Assert.AreEqual(ProfilerSummaryBuilder.NoFramesMessage, ex.Message);
        }

        [Test]
        public void SaveRecordedFrames_WithoutFrames_ThrowsWithoutWritingAFile()
        {
            // Arrange
            ProfilerDriver.ClearAllFrames();
            var path = Path.GetFullPath($"Temp/ProfilerOperationsAdapterTest_{Guid.NewGuid():N}.data");

            // Act
            var ex = Assert.Throws<InvalidOperationException>(() => _adapter.SaveRecordedFrames(path));

            // Assert
            Assert.AreEqual(ProfilerSummaryBuilder.NoFramesMessage, ex.Message);
            Assert.IsFalse(File.Exists(path));
        }

        [Test]
        public void SaveRecordedFrames_OutsideProject_ThrowsWithoutWritingAFile()
        {
            // Arrange
            var path = Path.Combine(Path.GetTempPath(), $"ProfilerOperationsAdapterTest_{Guid.NewGuid():N}.data");

            // Act & Assert
            Assert.Throws<ArgumentException>(() => _adapter.SaveRecordedFrames(path));
            Assert.IsFalse(File.Exists(path));
        }

        [Test]
        public void GetSettings_ReturnsModulesAndCallStacks()
        {
            // Arrange
            var memoryRecordMode = ProfilerDriver.memoryRecordMode;

            // Act
            var settings = _adapter.GetSettings();

            // Assert
            CollectionAssert.Contains(settings.modules.Select(m => m.name).ToArray(), "CPU Usage");
            CollectionAssert.Contains(
                new[] { ProfilerTargets.PlayMode, ProfilerTargets.EditMode, ProfilerTargets.Player }, settings.target);
            Assert.AreEqual(ProfilerDriver.deepProfiling, settings.deepProfiling);
            Assert.AreEqual((memoryRecordMode & ProfilerMemoryRecordMode.GCAlloc) != 0,
                settings.callStacks.Contains(ProfilerCallStackKinds.GCAlloc));
        }

        [Test]
        public void ApplySettings_SwitchesModulesInEveryWindow()
        {
            // Arrange
            _settingsToRestore = _adapter.GetSettings();
            var module = _settingsToRestore.modules.First(m => m.name != "CPU Usage").name;

            // Act
            var deactivatingNeedsReload = _adapter.ApplySettings(null, null, null, new[] { module });
            var deactivated = _adapter.GetSettings().modules.Single(m => m.name == module).active;
            _adapter.ApplySettings(null, null, new[] { module }, null);
            var activated = _adapter.GetSettings().modules.Single(m => m.name == module).active;

            // Assert
            Assert.IsFalse(deactivatingNeedsReload);
            Assert.IsFalse(deactivated);
            Assert.IsTrue(activated);
        }

        [Test]
        public void ApplySettings_SetsCallStacks_AndTheWindowToggle()
        {
            // Arrange
            _settingsToRestore = _adapter.GetSettings();
            var kinds = new[] { ProfilerCallStackKinds.GCAlloc, ProfilerCallStackKinds.JobHandleComplete };

            // Act
            _adapter.ApplySettings(null, kinds, null, null);

            // Assert
            var expected = ProfilerMemoryRecordMode.GCAlloc | ProfilerMemoryRecordMode.JobHandleComplete;
            Assert.AreEqual(expected, ProfilerDriver.memoryRecordMode);
            CollectionAssert.AreEqual(kinds, _adapter.GetSettings().callStacks);
            foreach (var window in Resources.FindObjectsOfTypeAll<ProfilerWindow>())
            {
                Assert.AreEqual(expected, GetWindowCallstackRecordMode(window));
            }
        }

        [Test]
        public void ApplySettings_WithNoCallStacks_TurnsCallStacksOff()
        {
            // Arrange
            _settingsToRestore = _adapter.GetSettings();
            _adapter.ApplySettings(null, new[] { ProfilerCallStackKinds.GCAlloc }, null, null);

            // Act
            _adapter.ApplySettings(null, Array.Empty<string>(), null, null);

            // Assert
            Assert.AreEqual(ProfilerMemoryRecordMode.None, ProfilerDriver.memoryRecordMode);
            CollectionAssert.IsEmpty(_adapter.GetSettings().callStacks);
        }

        [Test]
        public void ApplySettings_WithUnknownModule_ChangesNothing()
        {
            // Arrange
            _settingsToRestore = _adapter.GetSettings();
            var memoryRecordMode = ProfilerDriver.memoryRecordMode;
            var kinds = new[] { ProfilerCallStackKinds.UnsafeUtilityMalloc };

            // Act
            var ex = Assert.Throws<ArgumentException>(() =>
                _adapter.ApplySettings(null, kinds, new[] { "No Such Module" }, null));

            // Assert
            StringAssert.Contains("Profiler module not found: 'No Such Module'", ex.Message);
            StringAssert.Contains("CPU Usage", ex.Message);
            Assert.AreEqual(memoryRecordMode, ProfilerDriver.memoryRecordMode);
        }

        [Test]
        public void ApplySettings_WithCurrentDeepProfiling_DoesNotNeedReload()
        {
            // Act
            var needsReload = _adapter.ApplySettings(ProfilerDriver.deepProfiling, null, null, null);

            // Assert
            Assert.IsFalse(needsReload);
        }

        /// <summary>
        /// Reads the window's own copy of the call stack mode, which its Call Stacks toggle shows.
        /// </summary>
        private static ProfilerMemoryRecordMode GetWindowCallstackRecordMode(ProfilerWindow window)
        {
            var field = typeof(ProfilerWindow).GetField("m_CurrentCallstackRecordMode", NonPublicInstance);
            Assert.IsNotNull(field);
            return (ProfilerMemoryRecordMode)field.GetValue(window);
        }

        /// <summary>
        /// Reads the window's own recording state, which its Record button shows.
        /// </summary>
        private static bool IsWindowRecording(ProfilerWindow window)
        {
            var field = typeof(ProfilerWindow).GetField("m_Recording", NonPublicInstance);
            Assert.IsNotNull(field);
            return (bool)field.GetValue(window);
        }

        private static void SetWindowsRecording(bool enabled)
        {
            var method = typeof(ProfilerWindow).GetMethod("SetRecordingEnabled", NonPublicInstance);
            foreach (var window in Resources.FindObjectsOfTypeAll<ProfilerWindow>())
            {
                method?.Invoke(window, new object[] { enabled });
            }
        }
    }
}
