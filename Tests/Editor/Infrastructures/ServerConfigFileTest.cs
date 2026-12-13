using System.Diagnostics;
using System.IO;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Infrastructures;
using UnityEngine;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class ServerConfigFileTest
    {
        private string _directory;
        private string _path;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "ServerConfigFileTest", Path.GetRandomFileName());
            _path = Path.Combine(_directory, "config.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Test]
        public void Write_WritesServerUrlAndToken()
        {
            // Act
            ServerConfigFile.Write(_path, 54321, "test-token");

            // Assert
            var config = JsonUtility.FromJson<UnityServerConfig>(File.ReadAllText(_path));
            Assert.AreEqual("http://localhost:54321", config.serverUrl);
            Assert.AreEqual("test-token", config.token);
            Assert.IsFalse(File.Exists(_path + ".tmp"));
        }

        [Test]
        public void Write_MakesFileAndFolderAccessibleByOwnerOnly_OnMacOSAndLinux()
        {
            // Arrange
            var isMacOS = Application.platform == RuntimePlatform.OSXEditor;
            if (!isMacOS && Application.platform != RuntimePlatform.LinuxEditor)
            {
                Assert.Ignore("Windows keeps the ACL that the file inherits from the project folder.");
            }

            // A file from an earlier version, readable by everyone, and a temporary file left by a crash.
            Directory.CreateDirectory(_directory);
            File.WriteAllText(_path, "{}");
            File.WriteAllText(_path + ".tmp", "{}");

            // Act
            ServerConfigFile.Write(_path, 54321, "test-token");

            // Assert
            Assert.AreEqual("600", GetMode(_path, isMacOS));
            Assert.AreEqual("700", GetMode(_directory, isMacOS));
        }

        private static string GetMode(string path, bool isMacOS)
        {
            var startInfo = new ProcessStartInfo("stat", (isMacOS ? "-f %Lp " : "-c %a ") + $"\"{path}\"")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false
            };
            using var process = Process.Start(startInfo)!;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return output.Trim();
        }
    }
}
