using System;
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
            Assert.AreEqual("http://127.0.0.1:54321", config.serverUrl);
            Assert.AreEqual("test-token", config.token);
            Assert.IsFalse(File.Exists(_path + ".tmp"));
        }

        [Test]
        public void Write_ReplacesFile_WhenAnotherProcessHoldsItOpenForAWhile()
        {
            // Arrange
            // A reader that does not share deletion, as clients of earlier versions or antivirus scanners open the
            // file. On Windows the file cannot be replaced until it is closed.
            ServerConfigFile.Write(_path, 54321, "old-token");
            var reader = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var closing = System.Threading.Tasks.Task.Delay(200).ContinueWith(_ => reader.Dispose());

            // Act
            ServerConfigFile.Write(_path, 54321, "new-token");

            // Assert
            closing.Wait();
            var config = JsonUtility.FromJson<UnityServerConfig>(File.ReadAllText(_path));
            Assert.AreEqual("new-token", config.token);
        }

        [Test]
        public void Write_MakesFileAndFolderAccessibleByOwnerOnly_OnMacOSAndLinux()
        {
            // Arrange
            var isMacOS = Application.platform == RuntimePlatform.OSXEditor;
            if (!isMacOS && Application.platform != RuntimePlatform.LinuxEditor)
            {
                Assert.Ignore("Windows uses ACLs; see Write_RemovesEntriesInheritedForOtherAccounts_OnWindows.");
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
        public void Write_RemovesAclEntriesInheritedForOtherAccounts_OnMacOS()
        {
            // Arrange
            if (Application.platform != RuntimePlatform.OSXEditor)
            {
                Assert.Ignore("Only macOS keeps inherited ACL entries after chmod.");
            }

            // A project folder shared for reading with everyone, as Finder does, and a file from an earlier version
            // that inherits that entry. chmod alone keeps the entry, which allows reading before the mode is checked.
            _path = Path.Combine(_directory, "UniCortex", "config.json");
            Directory.CreateDirectory(_directory);
            Run("chmod", $"+a \"everyone allow list,search,readattr,read,file_inherit,directory_inherit\" \"{_directory}\"");
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, "{}");
            StringAssert.Contains("everyone", Run("ls", $"-le \"{_path}\""));

            // Act
            ServerConfigFile.Write(_path, 54321, "test-token");

            // Assert
            StringAssert.DoesNotContain("everyone", Run("ls", $"-led \"{Path.GetDirectoryName(_path)}\""));
            StringAssert.DoesNotContain("everyone", Run("ls", $"-le \"{_path}\""));
            StringAssert.Contains("test-token", File.ReadAllText(_path));
        }

        [Test]
        public void Write_RemovesEntriesInheritedForOtherAccounts_OnWindows()
        {
            // Arrange
            if (Application.platform != RuntimePlatform.WindowsEditor)
            {
                Assert.Ignore("macOS and Linux use file modes; see Write_MakesFileAndFolderAccessibleByOwnerOnly_OnMacOSAndLinux.");
            }

            // A project folder readable by the Users group, and a file from an earlier version that inherits that
            // entry. The entry is the only one with read access only, "(RX)"; the entries for the owner, SYSTEM and
            // Administrators have full control, "(F)". Account names are not compared, as they depend on the
            // language of Windows.
            _path = Path.Combine(_directory, "UniCortex", "config.json");
            Directory.CreateDirectory(_directory);
            RunIcacls($"\"{_directory}\" /grant *S-1-5-32-545:(OI)(CI)RX");
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, "{}");
            Assert.That(GetAclEntries(_path), Has.Some.Contains("(RX)"));

            // Act
            ServerConfigFile.Write(_path, 54321, "test-token");

            // Assert
            var folderEntries = GetAclEntries(Path.GetDirectoryName(_path)!);
            Assert.That(folderEntries, Has.Some.Contains("(F)"));
            Assert.That(folderEntries, Has.None.Contains("(RX)"));
            Assert.That(GetAclEntries(_path), Has.None.Contains("(RX)"));
            StringAssert.Contains("test-token", File.ReadAllText(_path));
        }

        /// <summary>
        /// The entries of the ACL, one per line of icacls. icacls also prints a summary line, in the language of
        /// Windows even with /q, which is left out: unlike an entry, it has no ":(".
        /// </summary>
        private static string[] GetAclEntries(string path)
        {
            return Array.FindAll(RunIcacls($"\"{path}\"").Split(new[] { '\r', '\n' }),
                line => line.Contains(":("));
        }

        private static string RunIcacls(string arguments)
        {
            var startInfo = new ProcessStartInfo("icacls", arguments)
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = Process.Start(startInfo)!;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            Assert.AreEqual(0, process.ExitCode, output);
            return output;
        }

        private static string Run(string fileName, string arguments)
        {
            var startInfo = new ProcessStartInfo(fileName, arguments)
            {
                RedirectStandardOutput = true,
                UseShellExecute = false
            };
            using var process = Process.Start(startInfo)!;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            Assert.AreEqual(0, process.ExitCode, output);
            return output;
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
