using System;
using System.Collections.Generic;
using Game.Controls;
using Game.UI.Layout;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Game.UI.Driving
{
    /// <summary>
    /// The way out of a failed docking manoeuvre: try again, let the yard driver do it, or go back. The simulation is paused
    /// while it is open, like the full map. Mouse, keyboard and pad (<see cref="UiFocus"/>).
    /// </summary>
    public sealed class DockChoicePanel : MonoBehaviour
    {
        const float W = 760f, Pad = 36f, ButtonH = 72f, NoteH = 34f;

        static DockChoicePanel s_Open;
        public static bool IsOpen => s_Open != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Open = null;

        UiViewport view;
        GameObject first;
        List<Selectable[]> pendingRows;
        float timeScale;
        bool paused, audioPaused;
        Action back;
        bool saveChoice;

        // A failed load or settlement needs an explicit decision. Escape must never discard progress.
        void Back()
        {
            if (!saveChoice || back != null) Close(back);
        }

        public static void OpenSave(string title, string note, string action, Action retry, Action menu, Action later)
        {
            if (s_Open != null || UiFocus.HasModal) return;
            s_Open = new GameObject("Zapis kursu").AddComponent<DockChoicePanel>();
            s_Open.saveChoice = true;
            s_Open.back = later;
            s_Open.Build(retry, menu, title, action, note);
        }

        /// <summary>Esc / pad Start: closes the panel. False when it is not open.</summary>
        public static bool HandleBack()
        {
            if (s_Open == null) return false;
            s_Open.Back();
            return true;
        }

        /// <param name="handOver">Null = not offered yet.</param>
        public static void Open(Action retry, Action handOver)
        {
            if (s_Open != null || UiFocus.HasModal) return;
            s_Open = new GameObject("DockChoicePanel").AddComponent<DockChoicePanel>();
            s_Open.Build(retry, handOver);
        }

        void Build(Action retry, Action handOver, string title = DockTexts.Title,
            string action = DockTexts.Retry, string note = DockTexts.RetryNote)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1150;   // above the HUD and the dock messages, below the settings (1200)
            gameObject.AddComponent<GraphicRaycaster>();
            var dim = Box("Dim", transform, UiPalette.Scrim);
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.offsetMin = dim.offsetMax = Vector2.zero;
            view = new UiViewport(canvas);
            view.Refresh();

            bool showBack = !saveChoice || back != null;
            float h = Pad + 48f + 24f + Item(retry) + Item(handOver) + (showBack ? ButtonH : 0f) + Pad;
            var panel = Box("Panel", view.SafeArea, UiPalette.Panel);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(W, h);
            float y = Pad;
            Label(panel, title, UiFonts.Strong, 34, UiPalette.Ink, y, 48f, TextAnchor.MiddleLeft);
            y += 48f + 24f;
            var rows = new List<Selectable[]>();
            if (retry != null) rows.Add(new Selectable[] { Choice(panel, action, note, ref y, retry) });
            if (handOver != null) rows.Add(new Selectable[] { Choice(panel,
                saveChoice ? "Wróć do menu" : DockTexts.HandOver,
                saveChoice ? "Ostatnie zmiany mogą przepaść." : DockTexts.HandOverNote, ref y, handOver) });
            if (showBack) rows.Add(new Selectable[] { Choice(panel, saveChoice ? "Jedź dalej i ponów za chwilę" : DockTexts.Back, null, ref y, back) });
            UiFocus.EnsureEventSystem();
            pendingRows = rows;
            EnableNavigation(BrakeKeyHeld());
            first = rows[0][0].gameObject;
            UiFocus.Push(this, first, true);

            timeScale = Time.timeScale;
            audioPaused = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            paused = true;
        }

        static float Item(Action action) => action == null ? 0f : ButtonH + NoteH + 22f;

        // The default UI action also treats the held brake (S or down) as menu navigation.
        // Confirm and cancel still work while the driver lifts their foot.
        static bool BrakeKeyHeld()
        {
            var keys = Keyboard.current;
            return keys != null && (keys.sKey.isPressed || keys.downArrowKey.isPressed);
        }

        void EnableNavigation(bool held)
        {
            if (held)
            {
                pendingRows[0][0].navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.Explicit };
                return;
            }
            UiFocus.ApplyGrid(new List<List<Selectable[]>> { pendingRows });
            pendingRows = null;
        }

        void Update()
        {
            if (pendingRows != null && !BrakeKeyHeld()) EnableNavigation(false);
            view.Refresh();
            UiFocus.RestoreIfLost(this, first);
        }

        void Close(Action then)
        {
            if (s_Open != this) return;   // the button and Esc in one frame
            s_Open = null;
            Resume();
            UiFocus.Pop(this, true);
            gameObject.SetActive(false);
            Destroy(gameObject);
            then?.Invoke();
        }

        // Also when the scene goes away with the panel open.
        void OnDestroy()
        {
            if (s_Open == this) s_Open = null;
            Resume();
            UiFocus.Pop(this, false);
        }

        void Resume()
        {
            if (!paused) return;
            paused = false;
            Time.timeScale = timeScale > 0f ? timeScale : 1f;
            AudioListener.pause = audioPaused;
        }

        Button Choice(RectTransform panel, string text, string note, ref float y, Action then)
        {
            var rt = Box(text, panel, UiPalette.Button);
            Top(rt, y, ButtonH);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = rt.GetComponent<Image>();
            button.onClick.AddListener(() => Close(then));
            UiFocus.Decorate(button, Back);
            var label = Label(rt, text, UiFonts.Strong, 26, UiPalette.Ink, 0f, ButtonH, TextAnchor.MiddleCenter);
            label.rectTransform.offsetMin = new Vector2(0f, label.rectTransform.offsetMin.y);
            label.rectTransform.offsetMax = new Vector2(0f, label.rectTransform.offsetMax.y);
            y += ButtonH;
            if (note == null) return button;
            Label(panel, note, UiFonts.Default, 20, UiPalette.InkMuted, y, NoteH, TextAnchor.MiddleLeft);
            y += NoteH + 22f;
            return button;
        }

        static void Top(RectTransform rt, float y, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(Pad, -y - height);
            rt.offsetMax = new Vector2(-Pad, -y);
        }

        static RectTransform Box(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            go.AddComponent<Image>().color = color;
            return rt;
        }

        static Text Label(RectTransform parent, string text, Font font, int size, Color color, float y, float height, TextAnchor align)
        {
            var go = new GameObject("Text", typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            Top(rt, y, height);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
