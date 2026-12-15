using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEditor.SceneManagement;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

namespace UniCortex.Editor.Infrastructures
{
    internal sealed class EditorSceneManagerAdapter : IEditorSceneManager
    {
        /// <summary>
        /// EditorSceneManager.ReloadScene(Scene) is internal, so call it through reflection. It is what the
        /// "Discard changes" item of the Hierarchy window's scene context menu calls (after its confirmation dialog).
        /// </summary>
        private static readonly MethodInfo s_reloadScene = typeof(UnityEditor.SceneManagement.EditorSceneManager)
            .GetMethod("ReloadScene", BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(Scene) },
                null);

        public bool CreateScene(string scenePath)
        {
            AssetUtility.EnsureParentFolderExists(scenePath);
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                UnityEditor.SceneManagement.NewSceneMode.Single);
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath))
            {
                throw new System.ArgumentException($"Failed to save scene at '{scenePath}'.");
            }

            return true;
        }

        public void OpenScene(string scenePath)
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
        }

        public GetHierarchyResponse GetHierarchy(int? parentInstanceId, int? depth)
        {
            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (parentInstanceId.HasValue)
            {
                return GetSubtree(parentInstanceId.Value, depth, prefabStage);
            }

            if (prefabStage != null)
            {
                var root = prefabStage.prefabContentsRoot;
                return new GetHierarchyResponse(new List<SceneHierarchy>(1)
                {
                    CreatePrefabStageEntry(prefabStage, GameObjectNodeBuilder.BuildNode(root.transform, depth))
                });
            }

            var activeScene = SceneManager.GetActiveScene();
            using (ListPool<Scene>.Get(out var loadedScenes))
            using (ListPool<UnityEngine.GameObject>.Get(out var roots))
            {
                LoadedScenes.Get(loadedScenes);
                var scenes = new List<SceneHierarchy>(loadedScenes.Count);
                for (var i = 0; i < loadedScenes.Count; i++)
                {
                    var scene = loadedScenes[i];

                    // Fills the pooled list in place of allocating the array of GetRootGameObjects().
                    scene.GetRootGameObjects(roots);
                    var nodes = new List<GameObjectNode>(roots.Count);
                    for (var j = 0; j < roots.Count; j++)
                    {
                        nodes.Add(GameObjectNodeBuilder.BuildNode(roots[j].transform, depth));
                    }

                    scenes.Add(new SceneHierarchy(scene.name, scene.path, scene == activeScene, nodes));
                }

                return new GetHierarchyResponse(scenes);
            }
        }

        /// <summary>
        /// Returns one entry for the scene (or the Prefab contents) that holds the GameObject, with only its subtree.
        /// </summary>
        private static GetHierarchyResponse GetSubtree(int instanceId, int? depth, PrefabStage prefabStage)
        {
            var go = UnityEditor.EditorUtility.InstanceIDToObject(instanceId) as UnityEngine.GameObject;
            if (go == null)
            {
                throw new System.ArgumentException($"GameObject with instanceId {instanceId} not found.");
            }

            // A GameObject of a Prefab asset (not opened in Prefab Mode) is in no scene.
            var scene = go.scene;
            if (!scene.IsValid())
            {
                throw new System.ArgumentException($"GameObject '{go.name}' is not in a loaded scene.");
            }

            var node = GameObjectNodeBuilder.BuildNode(go.transform, depth);
            var entry = prefabStage != null && scene == prefabStage.scene
                ? CreatePrefabStageEntry(prefabStage, node)
                : new SceneHierarchy(scene.name, scene.path, scene == SceneManager.GetActiveScene(),
                    new List<GameObjectNode>(1) { node });
            return new GetHierarchyResponse(new List<SceneHierarchy>(1) { entry });
        }

        /// <summary>
        /// The entry of the Prefab contents: named after the root, with the Prefab asset path as the scene path.
        /// </summary>
        private static SceneHierarchy CreatePrefabStageEntry(PrefabStage prefabStage, GameObjectNode node)
        {
            return new SceneHierarchy(prefabStage.prefabContentsRoot.name, prefabStage.assetPath, true,
                new List<GameObjectNode>(1) { node });
        }

        public IReadOnlyList<string> GetDirtyScenePaths()
        {
            var paths = new List<string>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty)
                {
                    paths.Add(scene.path);
                }
            }

            return paths;
        }

        public string GetDirtyPrefabStagePath()
        {
            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            return prefabStage != null && prefabStage.scene.isDirty ? prefabStage.assetPath : null;
        }

        public void DiscardChanges()
        {
            // Collect the scenes first: reloading a scene may change the loaded scene list.
            using (ListPool<Scene>.Get(out var dirtyScenes))
            {
                var sceneCount = SceneManager.sceneCount;
                for (var i = 0; i < sceneCount; i++)
                {
                    var scene = SceneManager.GetSceneAt(i);
                    if (scene.isDirty && !string.IsNullOrEmpty(scene.path))
                    {
                        dirtyScenes.Add(scene);
                    }
                }

                if (dirtyScenes.Count == 0)
                {
                    return;
                }

                if (s_reloadScene == null)
                {
                    throw new System.InvalidOperationException(
                        "Discarding scene changes is not supported in this Unity version " +
                        "(EditorSceneManager.ReloadScene was not found).");
                }

                for (var i = 0; i < dirtyScenes.Count; i++)
                {
                    var scene = dirtyScenes[i];
                    if (!(bool)s_reloadScene.Invoke(null, new object[] { scene }))
                    {
                        throw new System.InvalidOperationException($"Failed to reload scene '{scene.path}'.");
                    }
                }
            }
        }

        public void SaveActiveSceneAs(string scenePath)
        {
            var scene = SceneManager.GetActiveScene();

            // SaveScene overwrites the file without asking, while the save panel would ask first. Refuse instead,
            // so that another scene (possibly loaded) or asset is not replaced. Saving to its own path is a plain save.
            if (scenePath != scene.path && (File.Exists(scenePath) || Directory.Exists(scenePath)))
            {
                throw new System.ArgumentException(
                    $"'{scenePath}' already exists. Choose a path that does not exist yet.");
            }

            AssetUtility.EnsureParentFolderExists(scenePath);
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath))
            {
                throw new System.ArgumentException($"Failed to save scene at '{scenePath}'.");
            }
        }
    }
}
