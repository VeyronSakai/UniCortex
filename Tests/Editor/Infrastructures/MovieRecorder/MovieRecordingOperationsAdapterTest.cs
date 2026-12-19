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
            var name = movieRecorders.AddMovieRecorder(RecorderName, "Temp/" + RecorderName);
            var index = Array.Find(allRecorders.GetRecorderList(), entry => entry.name == name).index;
            movieRecorders.RemoveMovieRecorder(index);
            allRecorders.GetRecorderList();

            // Assert
            Assert.AreEqual(controllersBefore, Resources.FindObjectsOfTypeAll(s_controllerSettingsType).Length);
            Assert.AreEqual(recordersBefore, Resources.FindObjectsOfTypeAll(s_recorderSettingsType).Length);
        }

        [TestCase("../MovieRecordingOperationsAdapterTest.mp4")]
        [TestCase("Temp/<Take>/../../../MovieRecordingOperationsAdapterTest.mp4")]
        [TestCase("/tmp/MovieRecordingOperationsAdapterTest.mp4")]
        public void AddMovieRecorder_Throws_WithoutAddingRecorder_WhenOutputPathIsOutsideProject(string outputPath)
        {
            // Arrange
            var movieRecorders = new MovieRecordingOperationsAdapter();
            var allRecorders = new AllRecorderOperationsAdapter();
            var countBefore = allRecorders.GetRecorderList().Length;

            // Act & Assert
            Assert.Throws<ArgumentException>(() => movieRecorders.AddMovieRecorder(RecorderName, outputPath));
            Assert.AreEqual(countBefore, allRecorders.GetRecorderList().Length);
        }

        [Test]
        public void AddMovieRecorder_KeepsFolderAndWildcards_WhenOutputPathIsRelativeToProject()
        {
            // Arrange
            var movieRecorders = new MovieRecordingOperationsAdapter();
            var allRecorders = new AllRecorderOperationsAdapter();
            var projectRoot = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/');

            // Act
            var name = movieRecorders.AddMovieRecorder(RecorderName, "Temp/<Take>/" + RecorderName);

            // Assert
            var entry = Array.Find(allRecorders.GetRecorderList(), recorder => recorder.name == name);
            Assert.IsNotNull(entry);
            movieRecorders.RemoveMovieRecorder(entry.index);
            Assert.AreEqual($"{projectRoot}/Temp/<Take>/{RecorderName}.mp4", entry.outputPath);
        }
    }
}
#endif
