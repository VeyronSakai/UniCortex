using System.Collections.Generic;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    internal interface IEditorSceneManager
    {
        /// <summary>
        /// Creates an empty scene in place of the loaded scenes and saves it at scenePath, creating missing folders.
        /// Returns true; throws ArgumentException when the scene cannot be saved.
        /// </summary>
        bool CreateScene(string scenePath);
        void OpenScene(string scenePath);

        /// <summary>
        /// Returns the GameObject tree of every loaded scene (or the Prefab in Prefab Mode), or only the subtree of
        /// parentInstanceId when it is given, down to depth levels below the top-level GameObjects.
        /// </summary>
        GetHierarchyResponse GetHierarchy(int? parentInstanceId, int? depth);

        /// <summary>
        /// Returns the paths of the loaded scenes that have unsaved changes (an empty string for an untitled scene).
        /// </summary>
        IReadOnlyList<string> GetDirtyScenePaths();

        /// <summary>
        /// Returns the asset path of the Prefab open in Prefab Mode if it has unsaved changes, or null.
        /// With Auto Save on, the changes are saved as they are made, so it has none.
        /// </summary>
        string GetDirtyPrefabStagePath();

        /// <summary>
        /// Reloads every loaded scene that has a path and unsaved changes from disk, dropping the changes.
        /// Untitled scenes are left as they are, since they have no saved state to go back to.
        /// </summary>
        void DiscardChanges();

        /// <summary>
        /// Saves the active scene to the given path without the save panel, like File &gt; Save As.
        /// The scene then refers to the new path. Fails if another file already exists at the path.
        /// </summary>
        void SaveActiveSceneAs(string scenePath);
    }
}
