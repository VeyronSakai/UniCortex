using System;
using System.Collections.Generic;
using System.Linq;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    internal sealed class GameObjectOperationsAdapter : IGameObjectOperations
    {
        private const string ModifyParentUndoName = "Modify GameObject Parent";

        /// <summary>
        /// Uses the same search as the Hierarchy window's search field (SearchableEditorWindow.SearchMode.All),
        /// which covers every loaded scene, including the DontDestroyOnLoad scene in Play Mode.
        /// </summary>
        private const int HierarchySearchModeAll = 0;

        public FindGameObjectsResponse Get(string query, int? parentInstanceId, int? maxResults,
            bool includeComponents)
        {
            Transform parent = null;
            if (parentInstanceId.HasValue)
            {
                var parentObject = EditorUtility.InstanceIDToObject(parentInstanceId.Value) as GameObject;
                if (parentObject == null)
                {
                    throw new ArgumentException(
                        $"Parent GameObject with instanceId {parentInstanceId.Value} not found.");
                }

                parent = parentObject.transform;
            }

            var property = new HierarchyProperty(HierarchyType.GameObjects);

            // In Prefab Mode, search only the Prefab contents, as the Hierarchy window does.
            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null)
            {
                property.SetCustomScenes(new[] { prefabStage.scene.handle });
            }

            property.SetSearchFilter(query, HierarchySearchModeAll);

            var results = new List<GameObjectSearchResult>();
            var totalCount = 0;
            while (property.Next(null))
            {
                // Scene header rows are also returned; they have no GameObject.
                if (!(property.pptrValue is GameObject go))
                {
                    continue;
                }

                // IsChildOf is also true for the parent itself, which is not one of its descendants.
                if (parent != null && (go.transform == parent || !go.transform.IsChildOf(parent)))
                {
                    continue;
                }

                // Matches past maxResults are only counted, so that totalCount tells how many were left out.
                totalCount++;
                if (maxResults == null || results.Count < maxResults.Value)
                {
                    results.Add(BuildSearchResult(go, includeComponents));
                }
            }

            return new FindGameObjectsResponse(totalCount, results);
        }

        private static GameObjectSearchResult BuildSearchResult(GameObject go, bool includeComponents)
        {
            var components = includeComponents
                ? go.GetComponents<Component>()
                    .Where(c => c != null)
                    .Select(c => c.GetType().FullName)
                    .ToList()
                : new List<string>();

            return new GameObjectSearchResult(
                go.name,
                go.GetInstanceID(),
                go.activeSelf,
                go.tag,
                go.layer,
                go.isStatic,
                (int)go.hideFlags,
                components,
                go.scene.name,
                HierarchyPath.Of(go.transform));
        }

        public CreateGameObjectResponse Create(string name, int parentInstanceId, int? siblingIndex,
            bool useRectTransform)
        {
            GameObject parent = null;
            if (parentInstanceId != 0)
            {
                parent = EditorUtility.InstanceIDToObject(parentInstanceId) as GameObject;
                if (parent == null)
                {
                    throw new ArgumentException($"Parent GameObject with instanceId {parentInstanceId} not found.");
                }
            }

            // Mirror "Create Empty Child": children of UI objects get a RectTransform automatically.
            var needsRectTransform = useRectTransform || (parent != null && parent.transform is RectTransform);
            var go = needsRectTransform ? new GameObject(name, typeof(RectTransform)) : new GameObject(name);

            if (parent != null)
            {
                // Resets the local transform and inherits the parent's layer, like the Editor's create commands.
                GameObjectUtility.SetParentAndAlign(go, parent);
            }

            if (siblingIndex.HasValue)
            {
                // Unity places the object last when the index exceeds the sibling count.
                go.transform.SetSiblingIndex(siblingIndex.Value);
            }

            Undo.RegisterCreatedObjectUndo(go, "Create GameObject");
            return new CreateGameObjectResponse(go.name, go.GetInstanceID());
        }

        public void Delete(int instanceId)
        {
            var go = EditorUtility.InstanceIDToObject(instanceId) as GameObject;
            if (go == null)
            {
                throw new ArgumentException($"GameObject with instanceId {instanceId} not found.");
            }

            Undo.DestroyObjectImmediate(go);
        }

        public void Modify(int instanceId, string name, bool? activeSelf, string tag, int? layer,
            int? parentInstanceId, int? siblingIndex, bool worldPositionStays)
        {
            var go = EditorUtility.InstanceIDToObject(instanceId) as GameObject;
            if (go == null)
            {
                throw new ArgumentException($"GameObject with instanceId {instanceId} not found.");
            }

            Undo.RecordObject(go, "Modify GameObject");

            if (name != null)
            {
                go.name = name;
            }

            if (activeSelf.HasValue)
            {
                go.SetActive(activeSelf.Value);
            }

            if (tag != null)
            {
                go.tag = tag;
            }

            if (layer.HasValue)
            {
                go.layer = layer.Value;
            }

            if (parentInstanceId.HasValue)
            {
                if (parentInstanceId.Value == 0)
                {
                    Undo.SetTransformParent(go.transform, null, worldPositionStays, ModifyParentUndoName);
                }
                else
                {
                    var parent = EditorUtility.InstanceIDToObject(parentInstanceId.Value) as GameObject;
                    if (parent != null)
                    {
                        Undo.SetTransformParent(go.transform, parent.transform, worldPositionStays,
                            ModifyParentUndoName);
                    }
                }
            }

            if (siblingIndex.HasValue)
            {
                Undo.SetSiblingIndex(go.transform, siblingIndex.Value, "Modify GameObject Sibling Index");
            }
        }

        public DuplicateGameObjectResponse Duplicate(int instanceId, string name)
        {
            var source = EditorUtility.InstanceIDToObject(instanceId) as GameObject;
            if (source == null)
            {
                throw new ArgumentException($"GameObject with instanceId {instanceId} not found.");
            }

            // Group the duplicate and the rename so a single Undo reverts both.
            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();

            var clone = DuplicateLikeEditor(source);

            // The Editor already gave the clone a unique sibling name (e.g. "Foo (1)").
            if (!string.IsNullOrEmpty(name))
            {
                Undo.RecordObject(clone, "Duplicate GameObject");
                clone.name = name;
            }

            Undo.SetCurrentGroupName("Duplicate GameObject");
            Undo.CollapseUndoOperations(undoGroup);

            return new DuplicateGameObjectResponse(clone.name, clone.GetInstanceID());
        }

        /// <summary>
        /// Runs the Editor's own "Duplicate" command (Ctrl+D). Unlike Object.Instantiate, it keeps
        /// prefab instances (including nested ones) linked to their prefab, with their overrides.
        /// It also places the clone right after the source, names it, and registers Undo.
        /// The command works on the selection, so the caller's selection is restored afterwards.
        /// </summary>
        private static GameObject DuplicateLikeEditor(GameObject source)
        {
            var previousSelection = Selection.objects;
            GameObject clone;
            try
            {
                Selection.objects = new UnityEngine.Object[] { source };
                Unsupported.DuplicateGameObjectsUsingPasteboard();
                clone = Selection.activeGameObject;
            }
            finally
            {
                Selection.objects = previousSelection;
            }

            if (clone == null || clone == source)
            {
                throw new InvalidOperationException($"Failed to duplicate GameObject '{source.name}'.");
            }

            return clone;
        }
    }
}
