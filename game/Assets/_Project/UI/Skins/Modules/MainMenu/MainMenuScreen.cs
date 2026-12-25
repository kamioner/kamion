using Game.Core;
using Game.UI.Layout;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.MainMenu
{
    /// <summary>The main menu on screen: panel, game photo and focus. Destroy the object to close it.</summary>
    public sealed class MainMenuScreen : MonoBehaviour
    {
        PanelSettings panel;
        MainMenuView view;
        public MainMenuModel Model { get; private set; }

        public static MainMenuScreen Create(MainMenuModel model)
        {
            UiFocus.EnsureEventSystem();
            var go = new GameObject("MainMenu");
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
            var photo = Resources.Load<Texture2D>(BootMenu.BackgroundResource);
            screen.view = new MainMenuView(document.rootVisualElement, model, photo, "Wersja " + BuildInfo.Current.version);
            return screen;
        }

        public void SetCovered(bool covered) => view.SetCovered(covered);

        void Update() => view?.KeepFocus();

        void OnDestroy()
        {
            view?.Dispose();
            view = null;
            if (panel) Destroy(panel);
        }
    }
}
