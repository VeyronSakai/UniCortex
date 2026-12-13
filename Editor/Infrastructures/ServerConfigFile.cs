using System.IO;
using System.Runtime.InteropServices;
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
        /// Library/UniCortex/config.json of the open project.
        /// </summary>
        internal static string DefaultPath =>
            Path.Combine(
                Path.GetDirectoryName(Application.dataPath)!,
                "Library", "UniCortex", "config.json");

        /// <summary>
        /// Writes the server's URL and the token to the file at the path.
        /// On macOS and Linux, the file is readable by the owner only. On Windows, it keeps the ACL that it inherits
        /// from the project folder: whoever can write to the project can run code in the Editor anyway, by adding a
        /// script, so the token needs no stricter protection than the project.
        /// </summary>
        internal static void Write(string path, int port, string token)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var json = JsonUtility.ToJson(new UnityServerConfig($"http://localhost:{port}", token));
            if (Application.platform == RuntimePlatform.OSXEditor ||
                Application.platform == RuntimePlatform.LinuxEditor)
            {
                WriteReadableByOwnerOnly(path, json);
            }
            else
            {
                File.WriteAllText(path, json);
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
