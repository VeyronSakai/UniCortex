using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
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

        [SetUp]
        public void SetUp()
        {
            _adapter = new ProfilerOperationsAdapter();
            _windowWasOpen = Resources.FindObjectsOfTypeAll<ProfilerWindow>().Length > 0;
            _wasRecording = ProfilerDriver.enabled;
        }

        [TearDown]
        public void TearDown()
        {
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
            var ex = Assert.Throws<InvalidOperationException>(() => _adapter.GetSummary(10));

            // Assert
            Assert.AreEqual(ProfilerSummaryBuilder.NoFramesMessage, ex.Message);
        }

        [Test]
        public void SaveRecordedFrames_WithoutFrames_ThrowsWithoutWritingAFile()
        {
            // Arrange
            ProfilerDriver.ClearAllFrames();
            var path = Path.Combine(Path.GetTempPath(), $"ProfilerOperationsAdapterTest_{Guid.NewGuid():N}.data");

            // Act
            var ex = Assert.Throws<InvalidOperationException>(() => _adapter.SaveRecordedFrames(path));

            // Assert
            Assert.AreEqual(ProfilerSummaryBuilder.NoFramesMessage, ex.Message);
            Assert.IsFalse(File.Exists(path));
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
