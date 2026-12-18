using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using UniCortex.Editor.Domains.Models;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Writes Library/UniCortex/config.json (UnityServerConfig), from which the MCP server and the CLI read the
    /// server's URL and the session's token.
    /// </summary>
    internal static class ServerConfigFile
    {
        /// <summary>
        /// rw------- (0600): the file holds the token, so only its owner may read it.
        /// </summary>
        private const uint OwnerReadWriteMode = 0b110_000_000;

        /// <summary>
        /// rwx------ (0700) for the folder of the file.
        /// </summary>
        private const uint OwnerOnlyDirectoryMode = 0b111_000_000;

        /// <summary>
        /// Up to about one second in all, on the main thread while the server starts.
        /// </summary>
        private const int ReplaceAttempts = 20;

        private const int ReplaceRetryIntervalMilliseconds = 50;

        /// <summary>
        /// Library/UniCortex/config.json of the open project.
        /// </summary>
        internal static string DefaultPath =>
            Path.Combine(
                Path.GetDirectoryName(Application.dataPath)!,
                "Library", "UniCortex", "config.json");

        /// <summary>
        /// Writes the server's URL and the token to the file at the path, readable by its owner only: reading the
        /// token is enough to drive the Editor, and a project is often readable by more accounts than can
        /// write to it.
        /// </summary>
        internal static void Write(string path, int port, string token)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var json = JsonUtility.ToJson(new UnityServerConfig(HttpListenerServer.GetUrl(port), token));
            // Windows too: keeping the ACL inherited from the project would be enough only against accounts that can
            // write to the project, which can run code by adding a script anyway. An account that can only read the
            // project could still read the token, and the token alone lets it change the project.
            if (Application.platform == RuntimePlatform.WindowsEditor)
            {
                WriteReadableByOwnerOnlyOnWindows(path, json);
            }
            else
            {
                WriteReadableByOwnerOnly(path, json);
            }
        }

        /// <summary>
        /// Deletes the file at the path, if it exists.
        /// </summary>
        internal static void Delete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch
            {
                // The Editor is quitting: a file that cannot be deleted is overwritten at the next start.
            }
        }

        /// <summary>
        /// Permissions are checked only when a file is opened, so the token must never be in a file that someone
        /// else could have opened. The folder is restricted first, so that nobody else can open a file created in
        /// it; the token goes into a new file, which then replaces the old one (rename replaces it atomically, so a
        /// client never reads a half-written file), so a descriptor opened earlier on the old file does not see it.
        /// Mono in Unity has no File.SetUnixFileMode, hence libc.
        /// </summary>
        private static void WriteReadableByOwnerOnly(string path, string json)
        {
            Chmod(Path.GetDirectoryName(path)!, OwnerOnlyDirectoryMode);
            var temporaryPath = path + ".tmp";
            // A temporary file left by a crash may have been opened before the folder was restricted; a new file
            // has never been opened by anyone.
            File.Delete(temporaryPath);
            File.WriteAllText(temporaryPath, json);
            // Keeps the token unreadable to others even if the folder's mode is loosened later.
            Chmod(temporaryPath, OwnerReadWriteMode);
            // File.Move cannot replace an existing file in the .NET Framework profile that Editor assemblies are
            // compiled against by default.
            if (rename(temporaryPath, path) != 0)
            {
                throw new IOException($"rename failed for {temporaryPath} (errno {Marshal.GetLastWin32Error()}).");
            }
        }

        /// <summary>
        /// The same order as on macOS and Linux: the folder is restricted first, so that a new file created in it
        /// inherits an ACL for the owner only, and the token goes into a new file that then replaces the old one.
        /// The ACL is set with icacls, which ships with Windows.
        /// </summary>
        private static void WriteReadableByOwnerOnlyOnWindows(string path, string json)
        {
            RestrictDirectoryToOwnerOnWindows(Path.GetDirectoryName(path)!);
            var temporaryPath = path + ".tmp";
            File.Delete(temporaryPath);
            File.WriteAllText(temporaryPath, json);
            if (File.Exists(path))
            {
                // Replaces the file in one step, so a client never finds it missing. ReplaceFile keeps the ACL of
                // the replaced file, which restricting the folder has already reduced to the owner's entry it
                // inherits: icacls applies the folder's new inheritable entries to the files in it.
                ReplaceWithRetries(temporaryPath, path);
            }
            else
            {
                File.Move(temporaryPath, path);
            }
        }

        /// <summary>
        /// Replacing the file fails while another process has it open without FileShare.Delete, such as a scanner
        /// of an antivirus, or a client of an earlier version that reads the token. The file is then tried again for
        /// a short time, since the server does not start without it. A failed replace leaves both files unchanged.
        /// </summary>
        private static void ReplaceWithRetries(string temporaryPath, string path)
        {
            for (var attempt = 1;; attempt++)
            {
                try
                {
                    File.Replace(temporaryPath, path, null);
                    return;
                }
                catch (IOException) when (attempt < ReplaceAttempts)
                {
                    Thread.Sleep(ReplaceRetryIntervalMilliseconds);
                }
            }
        }

        /// <summary>
        /// Removes the entries the folder inherits from the project, and grants the current user full control of
        /// the folder and of everything in it. In a folder under the user's profile, icacls may keep the entries
        /// for SYSTEM and Administrators as explicit ones; those accounts can read any file anyway.
        /// </summary>
        private static void RestrictDirectoryToOwnerOnWindows(string directory)
        {
            // The account name rather than the SID: WindowsIdentity.User throws NotImplementedException in the Mono
            // runtime of the Editor.
            var account = WindowsIdentity.GetCurrent().Name;
            var startInfo = new ProcessStartInfo("icacls",
                $"\"{directory}\" /inheritance:r /grant:r \"{account}:(OI)(CI)F\" /q")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var process = Process.Start(startInfo)!;
            var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                throw new IOException(
                    $"icacls failed for {directory} (exit code {process.ExitCode}): {output.Trim()}");
            }
        }

        private static void Chmod(string path, uint mode)
        {
            if (chmod(path, mode) != 0)
            {
                throw new IOException($"chmod failed for {path} (errno {Marshal.GetLastWin32Error()}).");
            }
        }

        [DllImport("libc", SetLastError = true)]
        private static extern int chmod(string path, uint mode);

        [DllImport("libc", SetLastError = true)]
        private static extern int rename(string oldPath, string newPath);
    }
}
