using Game.UI.Layout;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

namespace Game.UI.Skins.MainMenu
{
    /// <summary>The main menu on screen: panel, game photo and focus. Destroy the object to close it.</summary>
    public sealed class MainMenuScreen : MonoBehaviour
    {
        PanelSettings panel;
        MainMenuView view;
        float previousScale;
        bool previousAudio, ownsPause;
        GameObject previousSelection, previousFirst;
        public static bool Paused { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPause() => Paused = false;
        public MainMenuModel Model { get; private set; }

        public static MainMenuScreen Create(MainMenuModel model)
        {
            UiFocus.EnsureEventSystem();
            var go = new GameObject(model.Pause == null ? "MainMenu" : "PauseMenu");
            go.SetActive(false);
            var screen = go.AddComponent<MainMenuScreen>();
            screen.Model = model;
            var panel = screen.panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            panel.sortingOrder = 1050; // Below settings (1200), "Informacje" (1210) and the creator menu (1100).
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            go.SetActive(true);
            // Loading a scene releases the photo, the menu holds the only reference.
            var photo = model.Pause == null ? Resources.Load<Texture2D>(BootMenu.BackgroundResource) : null;
            var events = EventSystem.current;
            if (model.Pause != null && events != null)
            {
                screen.previousSelection = events.currentSelectedGameObject;
                screen.previousFirst = events.firstSelectedGameObject;
            }
            screen.view = new MainMenuView(document.rootVisualElement, model, photo);
            if (model.Pause != null) screen.Freeze();
            return screen;
        }

        void Freeze()
        {
            previousScale = Time.timeScale;
            previousAudio = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            ownsPause = Paused = true;
            UiFocus.Push(this, null, false);
            var events = EventSystem.current;
            if (events == null) return;
            events.firstSelectedGameObject = null;
            events.SetSelectedGameObject(null);
        }

        public void ClosePause()
        {
            if (!ownsPause) return;
            ReleasePause();
            Destroy(gameObject);
        }

        void ReleasePause()
        {
            if (!ownsPause) return;
            ownsPause = Paused = false;
            Time.timeScale = previousScale;
            AudioListener.pause = previousAudio;
            UiFocus.Pop(this, false);
            var events = EventSystem.current;
            if (events == null || events.alreadySelecting) return;
            events.firstSelectedGameObject = previousFirst;
            events.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
        }

        public void Back() => view.Back();

        public void SetCovered(bool covered) => view.SetCovered(covered);

        void Update() => view?.KeepFocus();

        void OnDestroy()
        {
            ReleasePause();
            view?.Dispose();
            view = null;
            if (panel) Destroy(panel);
        }
    }
}
