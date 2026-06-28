using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AI.TestRun.Editor
{
    internal static class AIEditorLiveAutomationUtility
    {
        [Serializable]
        private sealed class EditorStateSnapshot
        {
            public bool isPlaying;
            public string activeScenePath;
        }

        public static string GetStateJson()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            EditorStateSnapshot snapshot = new EditorStateSnapshot
            {
                isPlaying = EditorApplication.isPlaying,
                activeScenePath = activeScene.path ?? string.Empty
            };
            return JsonUtility.ToJson(snapshot);
        }

        public static string RestoreScene(string scenePath)
        {
            if (string.IsNullOrWhiteSpace(scenePath))
            {
                return "No scene path specified for restore.";
            }

            EditorSceneManager.OpenScene(scenePath);
            return "Restored scene: " + scenePath;
        }

        public static string RequestQuitEditor()
        {
            EditorApplication.delayCall += () => EditorApplication.Exit(0);
            return "Editor quit requested.";
        }
    }
}
