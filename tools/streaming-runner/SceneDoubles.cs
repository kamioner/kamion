using System;

namespace UnityEngine
{
    sealed class AsyncOperation
    {
        bool m_Allowed = true;

        public int ActivationGrants { get; private set; }
        public event Action<AsyncOperation> completed;

        public bool allowSceneActivation
        {
            get => m_Allowed;
            set
            {
                if (value && !m_Allowed) ActivationGrants++;
                m_Allowed = value;
            }
        }

        public void Complete()
        {
            if (!allowSceneActivation) throw new InvalidOperationException("The operation is still blocked.");
            completed?.Invoke(this);
        }
    }
}

namespace UnityEngine.SceneManagement
{
    enum LoadSceneMode { Single, Additive }

    sealed class Scene
    {
        public string name;
        public bool isLoaded = true;
        public bool IsValid() => true;
    }

    static class SceneManager
    {
        public static event Action<Scene, LoadSceneMode> sceneLoaded;
        public static bool FailNextLoad { get; set; }
        public static AsyncOperation LastUnload { get; private set; }
        public static Scene UnloadedScene { get; private set; }
        public static int Unloads { get; private set; }

        public static AsyncOperation LoadSceneAsync(string name, LoadSceneMode mode)
        {
            if (!FailNextLoad) return new AsyncOperation();
            FailNextLoad = false;
            return null;
        }

        public static Action<Scene, LoadSceneMode> CaptureLoadedCallbacks() => sceneLoaded;

        public static void Deliver(Scene scene, LoadSceneMode mode) => sceneLoaded?.Invoke(scene, mode);

        public static AsyncOperation UnloadSceneAsync(Scene scene)
        {
            UnloadedScene = scene;
            Unloads++;
            var unload = new AsyncOperation();
            unload.completed += _ => scene.isLoaded = false;
            LastUnload = unload;
            return unload;
        }
    }
}
