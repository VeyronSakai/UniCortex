using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace UniCortex.Editor.Infrastructures
{
    internal static class LoadedScenes
    {
        /// <summary>
        /// EditorSceneManager.GetDontDestroyOnLoadScene() is internal, so call it through reflection.
        /// If it is missing in a future Unity version, the DontDestroyOnLoad scene is simply skipped.
        /// </summary>
        private static readonly MethodInfo s_getDontDestroyOnLoadScene = typeof(EditorSceneManager).GetMethod(
            "GetDontDestroyOnLoadScene", BindingFlags.NonPublic | BindingFlags.Static, null, Type.EmptyTypes, null);

        /// <summary>
        /// Adds every loaded scene to the list in Hierarchy window order.
        /// In Play Mode the DontDestroyOnLoad scene is appended when it has any root objects.
        /// The caller passes the list, usually one from ListPool, so that a call allocates none.
        /// </summary>
        public static void Get(List<Scene> scenes)
        {
            var sceneCount = SceneManager.sceneCount;
            for (var i = 0; i < sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.IsValid() && scene.isLoaded)
                {
                    scenes.Add(scene);
                }
            }

            if (EditorApplication.isPlaying)
            {
                var dontDestroyOnLoadScene = GetDontDestroyOnLoadScene();
                if (dontDestroyOnLoadScene.IsValid() && dontDestroyOnLoadScene.rootCount > 0)
                {
                    scenes.Add(dontDestroyOnLoadScene);
                }
            }
        }

        private static Scene GetDontDestroyOnLoadScene()
        {
            return s_getDontDestroyOnLoadScene?.Invoke(null, null) is Scene scene ? scene : default;
        }
    }
}
