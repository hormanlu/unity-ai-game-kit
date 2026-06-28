using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AI.Core.Subsystem
{
    internal static class AISubsystemBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!scene.IsValid())
            {
                return;
            }

            if ((mode == LoadSceneMode.Single || scene == SceneManager.GetActiveScene())
                && AISubsystemRuntime.TryGetHost(out AISubsystemHost host))
            {
                host.RefreshSceneScopedManagers(scene);
            }
        }
    }
}
