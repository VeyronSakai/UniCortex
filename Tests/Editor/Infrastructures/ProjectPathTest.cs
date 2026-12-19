using System;
using System.IO;
using NUnit.Framework;
using UniCortex.Editor.Infrastructures;
using UnityEngine;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class ProjectPathTest
    {
        private static readonly string s_projectRoot = Path.GetDirectoryName(Application.dataPath);

        [Test]
        public void ResolveInProject_ReturnsAbsolutePath_WhenPathIsRelativeToProject()
        {
            // Act
            var fullPath = ProjectPath.ResolveInProject("Temp/Sub/../capture.data", "savePath");

            // Assert
            Assert.AreEqual(Path.Combine(s_projectRoot, "Temp", "capture.data"), fullPath);
        }

        [Test]
        public void ResolveInProject_ReturnsPath_WhenAbsolutePathIsInsideProject()
        {
            // Arrange
            var path = Path.Combine(s_projectRoot, "Temp", "capture.data");

            // Act
            var fullPath = ProjectPath.ResolveInProject(path, "savePath");

            // Assert
            Assert.AreEqual(path, fullPath);
        }

        [TestCase("../capture.data")]
        [TestCase("Temp/../../capture.data")]
        [TestCase("/tmp/capture.data")]
        [TestCase(".")]
        [TestCase("")]
        public void ResolveInProject_Throws_WhenPathIsOutsideProject(string path)
        {
            // Act & Assert
            var ex = Assert.Throws<ArgumentException>(() => ProjectPath.ResolveInProject(path, "savePath"));
            StringAssert.StartsWith("savePath", ex.Message);
        }

        [Test]
        public void ResolveInProject_Throws_WhenSiblingFolderNameStartsWithProjectName()
        {
            // Arrange
            var path = s_projectRoot + "Other" + Path.DirectorySeparatorChar + "capture.data";

            // Act & Assert
            Assert.Throws<ArgumentException>(() => ProjectPath.ResolveInProject(path, "savePath"));
        }
    }
}
