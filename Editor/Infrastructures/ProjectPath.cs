using System;
using System.IO;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Keeps the files that requests name inside the project folder. A request must not be able to write anywhere
    /// else: with a flaw in the server's request checks, another party could otherwise replace any file of the user
    /// who runs the Editor.
    /// </summary>
    internal static class ProjectPath
    {
        /// <summary>
        /// The absolute path of the project folder (the parent of Assets). Main thread only.
        /// </summary>
        public static string Root => Path.GetFullPath(Path.GetDirectoryName(Application.dataPath)!);

        /// <summary>
        /// Returns the absolute path of a path given absolute or relative to the project root. Links are not
        /// followed: a link inside the project that leads out of it is the user's own choice. Main thread only.
        /// </summary>
        /// <exception cref="ArgumentException">The path is empty, invalid or outside the project folder.</exception>
        public static string ResolveInProject(string path, string parameterName)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException($"{parameterName} must not be empty.");
            }

            var projectRoot = Root;
            string fullPath;
            try
            {
                // Path.Combine returns path itself when it is absolute.
                fullPath = Path.GetFullPath(Path.Combine(projectRoot, path));
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException ||
                                       ex is PathTooLongException)
            {
                throw new ArgumentException($"{parameterName} is not a valid path: '{path}'.", ex);
            }

            // The separator keeps a sibling folder whose name starts with the project's name out. File names differ
            // only by case on Windows, where an absolute path may spell the drive letter either way.
            var comparison = Application.platform == RuntimePlatform.WindowsEditor
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (!fullPath.StartsWith($"{projectRoot}{Path.DirectorySeparatorChar}", comparison))
            {
                throw new ArgumentException(
                    $"{parameterName} must be inside the project folder ({projectRoot}): '{path}'.");
            }

            return fullPath;
        }
    }
}
