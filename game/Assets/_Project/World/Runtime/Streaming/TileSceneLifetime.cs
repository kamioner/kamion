using System;

namespace Game.World.Streaming
{
    /// <summary>Owns one additive scene from load through unload, including after its streamer has exited.</summary>
    public sealed class TileSceneLifetime<TScene>
    {
        Action<TScene> m_Adopt;
        readonly Action m_AllowActivation;
        readonly Action<TScene, Action> m_Unload;
        readonly Action m_Release;
        TScene m_Scene;
        bool m_SceneReceived, m_LoadCompleted, m_Retired, m_UnloadStarted;

        public bool IsFinished { get; private set; }

        public TileSceneLifetime(Action<TScene> adopt, Action allowActivation,
            Action<TScene, Action> unload, Action release)
        {
            m_Adopt = adopt;
            m_AllowActivation = allowActivation;
            m_Unload = unload;
            m_Release = release;
        }

        public void SceneLoaded(TScene scene)
        {
            if (m_SceneReceived || IsFinished) return;
            m_SceneReceived = true;
            m_Scene = scene;
            var adopt = m_Adopt;
            m_Adopt = null;
            adopt?.Invoke(scene);
        }

        public void LoadCompleted()
        {
            if (m_LoadCompleted) return;
            m_LoadCompleted = true;
            if (!m_SceneReceived) Retire();
            TryUnload();
        }

        public void Retire()
        {
            if (m_Retired) return;
            m_Retired = true;
            m_Adopt = null;
            if (!m_LoadCompleted) m_AllowActivation();
            TryUnload();
        }

        void TryUnload()
        {
            if (!m_Retired || !m_LoadCompleted || m_UnloadStarted) return;
            m_UnloadStarted = true;
            if (m_SceneReceived) m_Unload(m_Scene, Finish);
            else Finish();
        }

        void Finish()
        {
            if (IsFinished) return;
            IsFinished = true;
            m_Release();
        }
    }
}
