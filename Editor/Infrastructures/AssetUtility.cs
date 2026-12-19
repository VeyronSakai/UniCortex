using System;
using UnityEditor;

namespace UniCortex.Editor.Infrastructures
{
    internal static class AssetUtility
    {
        /// <summary>
        /// Creates every missing folder between the project root and the asset, one level at a time,
        /// because AssetDatabase.CreateAsset and friends fail when the parent folder does not exist. Every request
        /// that creates an asset passes its path through here, so this is also where a path that leaves the project
        /// (absolute, or with ".." in it) is refused.
        /// </summary>
        public static void EnsureParentFolderExists(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                throw new ArgumentException("Asset path must not be empty.");
            }

            var normalized = assetPath.Replace('\\', '/');
            if (normalized[0] == '/' || normalized.Contains(":") || ContainsParentSegment(normalized))
            {
                throw new ArgumentException(
                    $"Asset path must be under 'Assets/', without '..' (got '{assetPath}').");
            }

            var separatorIndex = normalized.LastIndexOf('/');
            if (separatorIndex <= 0)
            {
                throw new ArgumentException(
                    $"Asset path must be under 'Assets/' (got '{assetPath}').");
            }

            EnsureFolderExists(normalized[..separatorIndex], assetPath);
        }

        private static bool ContainsParentSegment(string normalizedPath)
        {
            return normalizedPath == ".." || normalizedPath.StartsWith("../", StringComparison.Ordinal) ||
                   normalizedPath.EndsWith("/..", StringComparison.Ordinal) ||
                   normalizedPath.Contains("/../");
        }

        private static void EnsureFolderExists(string folderPath, string assetPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            var separatorIndex = folderPath.LastIndexOf('/');
            if (separatorIndex <= 0)
            {
                throw new ArgumentException(
                    $"Asset path must be under 'Assets/' (got '{assetPath}').");
            }

            var parentPath = folderPath[..separatorIndex];
            var folderName = folderPath[(separatorIndex + 1)..];
            if (string.IsNullOrEmpty(folderName))
            {
                throw new ArgumentException($"Asset path contains an empty folder name (got '{assetPath}').");
            }

            EnsureFolderExists(parentPath, assetPath);

            var guid = AssetDatabase.CreateFolder(parentPath, folderName);
            if (string.IsNullOrEmpty(guid) || !AssetDatabase.IsValidFolder(folderPath))
            {
                throw new ArgumentException($"Failed to create folder '{folderPath}' for asset '{assetPath}'.");
            }
        }

        /// <summary>
        /// Creates the parent folders, then the asset, and reports a failure as an invalid request
        /// instead of letting UnityException surface as an internal server error.
        /// </summary>
        public static void CreateAsset(UnityEngine.Object asset, string assetPath)
        {
            EnsureParentFolderExists(assetPath);

            try
            {
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            catch (UnityEngine.UnityException ex)
            {
                throw new ArgumentException($"Failed to create asset at '{assetPath}': {ex.Message}", ex);
            }
        }
    }
}
