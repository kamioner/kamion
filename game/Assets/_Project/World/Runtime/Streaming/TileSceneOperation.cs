using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.World.Streaming
{
    static class TileSceneOperation
    {
        // sceneLoaded is global and carries no AsyncOperation. Keep one owner per tile name
        // until its exact Scene handle is gone, including across streamer instances.
        static readonly HashSet<string> s_Reserved = new HashSet<string>(StringComparer.Ordinal);

        public static bool IsReserved(string sceneName) => s_Reserved.Contains(sceneName);

        public static TileSceneLifetime<Scene> Start(string sceneName, Action<Scene> adopt,
            Action releaseLease, out AsyncOperation operation)
        {
            if (!s_Reserved.Add(sceneName))
                throw new InvalidOperationException($"Scene {sceneName} already has a streaming owner.");
            try
            {
                operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            }
            catch
            {
                s_Reserved.Remove(sceneName);
                throw;
            }
            if (operation == null)
            {
                s_Reserved.Remove(sceneName);
                return null;
            }

            var load = operation;
            load.allowSceneActivation = false;
            var lifetime = new TileSceneLifetime<Scene>(adopt, AllowActivation, Unload, Release);
            SceneManager.sceneLoaded += OnLoaded;
            load.completed += OnCompleted;
            return lifetime;

            void AllowActivation()
            {
                if (!load.allowSceneActivation) load.allowSceneActivation = true;
            }

            void OnLoaded(Scene scene, LoadSceneMode mode)
            {
                if (mode != LoadSceneMode.Additive || scene.name != sceneName) return;
                SceneManager.sceneLoaded -= OnLoaded;
                lifetime.SceneLoaded(scene);
            }

            void OnCompleted(AsyncOperation completed)
            {
                load.completed -= OnCompleted;
                SceneManager.sceneLoaded -= OnLoaded;
                lifetime.LoadCompleted();
            }

            void Release()
            {
                try { releaseLease?.Invoke(); }
                finally { s_Reserved.Remove(sceneName); }
            }
        }

        static void Unload(Scene scene, Action done)
        {
            // A Single scene transition may have removed it already.
            var op = scene.IsValid() && scene.isLoaded ? SceneManager.UnloadSceneAsync(scene) : null;
            if (op != null) op.completed += _ => done();
            else done();
        }
    }
}
