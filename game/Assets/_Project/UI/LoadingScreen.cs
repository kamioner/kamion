using System.Globalization;
using Game.Controls;
using Game.UI.Layout;
using Game.UI.Skins;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Loading screen of a drive: the place, one bar with the real progress and what is being prepared now, in the colours of
    /// the chosen skin (<see cref="SkinCatalog"/>). Opaque, above every other canvas, owns the menu focus
    /// (<see cref="UiFocus"/>), so neither the menu below nor the truck gets a key. No animation of its own: a bar that
    /// moves without progress would lie.
    /// </summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        /// <summary>Above all game canvases (highest: 1300, key bindings).</summary>
        public const int SortingOrder = 30000;
        const float BarW = 492f, BarH = 10f;

        UiViewport m_View;
        Text m_Stage, m_Percent;
        RectTransform m_Fill;
        int m_ShownPercent = -1;

        public string StageText => m_Stage.text;
        public float Shown => m_Fill.anchorMax.x;

        /// <summary><paramref name="cam"/> null = screen-space overlay; a camera = capture / test.</summary>
        public static LoadingScreen Create(Camera cam, string place)
        {
            var s = new GameObject("LoadingScreen").AddComponent<LoadingScreen>();
            s.Build(cam, place);
            return s;
        }

        void Build(Camera cam, string place)
        {
            Color panel = UiPalette.Panel, ink = UiPalette.Ink, muted = UiPalette.InkMuted, accent = UiPalette.Accent, row = UiPalette.Row;
            try
            {
                var skin = SkinCatalog.Current;
                panel = skin.Panel; ink = skin.Ink; muted = skin.Muted; accent = skin.Accent; row = skin.Row;
            }
            catch (System.FormatException e) { Debug.LogWarning("[STARTUP] loading screen without a skin: " + e.Message); }
            panel.a = 1f;   // skins are translucent over the game; nothing may show through here

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = cam != null ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam != null ? Mathf.Max(cam.nearClipPlane * 2f, 0.12f) : 1f;
            canvas.sortingOrder = SortingOrder;
            gameObject.AddComponent<GraphicRaycaster>();

            var back = Box("Background", transform, panel);
            back.anchorMin = Vector2.zero; back.anchorMax = Vector2.one;
            back.offsetMin = back.offsetMax = Vector2.zero;
            back.GetComponent<Image>().raycastTarget = true;   // swallows clicks meant for the menu below

            var texture = Resources.Load<Texture2D>(BootMenu.BackgroundResource);
            if (texture != null)
            {
                var photo = new GameObject("Photo", typeof(RectTransform), typeof(RawImage)) { layer = 5 };
                photo.transform.SetParent(back, false);
                var image = photo.GetComponent<RawImage>();
                image.texture = texture;
                image.raycastTarget = false;
                var fit = photo.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = texture.width / (float)texture.height;
            }

            m_View = new UiViewport(canvas);
            m_View.Refresh();
            var rail = Box("Rail", m_View.SafeArea, panel);
            rail.anchorMin = Vector2.zero;
            rail.anchorMax = Vector2.up;
            rail.pivot = new Vector2(0f, .5f);
            rail.sizeDelta = new Vector2(BarW + 88f, 0f);
            rail.anchoredPosition = Vector2.zero;
            Label("Place", rail, place, 40, UiFonts.Strong, ink, TextAnchor.LowerLeft, 34f, 120f, BarW);
            var track = Box("Track", rail, row);
            track.sizeDelta = new Vector2(BarW, BarH);
            m_Fill = Box("Fill", track, accent);
            m_Fill.anchorMin = Vector2.zero; m_Fill.anchorMax = new Vector2(0f, 1f);
            m_Fill.offsetMin = m_Fill.offsetMax = Vector2.zero;
            m_Stage = Label("Stage", rail, "", 24, UiFonts.Default, muted, TextAnchor.UpperLeft, -34f, 72f, BarW - 88f);
            m_Stage.rectTransform.anchoredPosition += Vector2.left * 44f;
            m_Percent = Label("Percent", rail, "", 24, UiFonts.Default, muted, TextAnchor.UpperRight, -34f, 40f, BarW);

            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);   // Enter must not press the menu button again
            UiFocus.Push(this, null, false);
        }

        static RectTransform Box(string name, Transform parent, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)) { layer = 5 };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = c; img.raycastTarget = false;
            return rt;
        }

        static Text Label(string name, Transform parent, string text, int size, Font font, Color c, TextAnchor anchor, float y, float h, float w)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text)) { layer = 5 };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(0f, y + (y > 0f ? h * 0.5f - BarH : -h * 0.5f + BarH));
            var t = go.GetComponent<Text>();
            t.text = text ?? ""; t.font = font; t.fontSize = size; t.color = c; t.alignment = anchor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Min(18, size); t.resizeTextMaxSize = size;
            return t;
        }

        /// <summary>Shows the real progress (0..1) and what is being prepared. Allocates only when the text changes.</summary>
        public void Show(float progress, string stage)
        {
            progress = Mathf.Clamp01(progress);
            m_Fill.anchorMax = new Vector2(progress, 1f);
            if (m_Stage.text != stage) m_Stage.text = stage;
            int percent = Mathf.FloorToInt(progress * 100f);
            if (percent == m_ShownPercent) return;
            m_ShownPercent = percent;
            m_Percent.text = percent.ToString(CultureInfo.InvariantCulture) + "%";
        }

        void Update() => m_View?.Refresh();

        void OnDestroy() => UiFocus.Pop(this, false);
    }
}
