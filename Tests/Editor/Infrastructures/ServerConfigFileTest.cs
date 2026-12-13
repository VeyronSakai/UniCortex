using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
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
            Assert.AreEqual("http://127.0.0.1:54321", config.serverUrl);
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
                Assert.Ignore("Windows uses ACLs; see Write_GivesFolderOnlyOwnersAclEntry_OnWindows.");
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

        [Test]
        public void Write_GivesFolderOnlyOwnersAclEntry_OnWindows()
        {
            // Arrange
            if (Application.platform != RuntimePlatform.WindowsEditor)
            {
                Assert.Ignore("macOS and Linux use file modes; see Write_MakesFileAndFolderAccessibleByOwnerOnly_OnMacOSAndLinux.");
            }

            // A file from an earlier version, with the ACL inherited from the parent folder.
            Directory.CreateDirectory(_directory);
            File.WriteAllText(_path, "{}");

            // Act
            ServerConfigFile.Write(_path, 54321, "test-token");

            // Assert
            // icacls /q prints one line per entry (the first one starts with the path), and "(I)" marks an
            // inherited entry.
            var folderEntries = GetAclEntries(_directory);
            Assert.AreEqual(1, folderEntries.Length, string.Join("\n", folderEntries));
            StringAssert.Contains(WindowsIdentity.GetCurrent().Name, folderEntries[0]);
            StringAssert.DoesNotContain("(I)", folderEntries[0]);
            var fileEntries = GetAclEntries(_path);
            Assert.AreEqual(1, fileEntries.Length, string.Join("\n", fileEntries));
            StringAssert.Contains(WindowsIdentity.GetCurrent().Name, fileEntries[0]);
        }

        private static string[] GetAclEntries(string path)
        {
            var startInfo = new ProcessStartInfo("icacls", $"\"{path}\" /q")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = Process.Start(startInfo)!;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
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
