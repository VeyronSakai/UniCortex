#if UNICORTEX_RECORDER
using System;
using System.IO;
using NUnit.Framework;
using UniCortex.Editor.Infrastructures;
using UnityEngine;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class MovieRecordingOperationsAdapterTest
    {
        private const string RecorderName = "MovieRecordingOperationsAdapterTest";

        // The test assembly does not reference the Recorder package, so its types are found by name.
        private static readonly Type s_controllerSettingsType =
            Type.GetType("UnityEditor.Recorder.RecorderControllerSettings, Unity.Recorder.Editor", true);

        private static readonly Type s_recorderSettingsType =
            Type.GetType("UnityEditor.Recorder.RecorderSettings, Unity.Recorder.Editor", true);

        [Test]
        public void AddGetListAndRemove_LeaveNoRecorderSettingsBehind()
        {
            // Arrange
            var movieRecorders = new MovieRecordingOperationsAdapter();
            var allRecorders = new AllRecorderOperationsAdapter();
            var controllersBefore = Resources.FindObjectsOfTypeAll(s_controllerSettingsType).Length;
            var recordersBefore = Resources.FindObjectsOfTypeAll(s_recorderSettingsType).Length;

            // Act
            var name = movieRecorders.AddMovieRecorder(RecorderName, Path.Combine(Path.GetTempPath(), RecorderName));
            var index = Array.Find(allRecorders.GetRecorderList(), entry => entry.name == name).index;
            movieRecorders.RemoveMovieRecorder(index);
            allRecorders.GetRecorderList();

            // Assert
            Assert.AreEqual(controllersBefore, Resources.FindObjectsOfTypeAll(s_controllerSettingsType).Length);
            Assert.AreEqual(recordersBefore, Resources.FindObjectsOfTypeAll(s_recorderSettingsType).Length);
        }
    }
}
#endif
