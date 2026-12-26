using System.Globalization;
using Game.Controls;
using Game.UI.Layout;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.UI.Driving
{
    /// <summary>Words of the docking help in one place (texts: with the first-hour department).</summary>
    public static class DockTexts
    {
        public const string ToGo = "Jeszcze", Offset = "Od osi", Angle = "Kąt";
        public const string InPlace = "W polu", TooDeep = "Za głęboko",
            WrongWay = "Naczepa stoi przodem do rampy";
        public const string Title = "Cofanie do rampy", Retry = "Spróbuj od nowa", HandOver = "Oddaj placowemu", Back = "Wróć do jazdy";
        public const string RetryNote = "Zestaw wraca tam, gdzie zaczęło się cofanie. Kurs trwa dalej.";
        public const string HandOverNote = "Placowy ustawi naczepę. Dostawa się liczy, manewr nie dostaje oceny.";
        public const string Returned = "Zestaw stoi w miejscu startu cofania.", Stop = "Zatrzymaj zestaw, żeby wybrać.";
        public const string Taken = "Miejsce jest zajęte. Spróbuj za chwilę.";
        public const string PlacedResult = "Naczepę ustawił placowy.";

        public static string Prompt(string keys, bool handOver) =>
            keys == null ? handOver ? Retry + " albo oddaj placowemu" : Retry
                : "Przytrzymaj " + keys + (handOver ? ": od nowa albo placowy" : ": od nowa");

        public static string Result(double offsetM, double angleDeg, int attempt, bool perfect)
        {
            var ci = CultureInfo.InvariantCulture;
            return (perfect ? attempt == 1 ? "Idealnie za pierwszym razem. " : "Idealnie. " : "Naczepa w polu. ") +
                   (System.Math.Abs(offsetM) * 100).ToString("F0", ci) + " cm od osi, kąt " +
                   System.Math.Abs(angleDeg).ToString("F0", ci) + "°" + (attempt > 1 ? ", próba " + attempt.ToString(ci) + "." : ".");
        }
    }

    /// <summary>
    /// Readings under the reversing camera picture (how far, how far off the centre line, angle) and one message line below:
    /// the way out of a failed manoeuvre or its result. Lives in the driving HUD, all strings of the readings are built once,
    /// so nothing is allocated while driving.
    /// </summary>
    public sealed class DockHelpView
    {
        public const float RowH = 40f, MessageH = 40f, Gap = 6f;
        const int MaxTenths = 400;   // 40.0 m, further away the camera shows nothing useful
        const string FarText = "> 40 m";

        static string[] s_Metres, s_Left, s_Right, s_Degrees;

        readonly RectTransform camera, row, message;
        readonly Text[] captions = new Text[3], values = new Text[3];
        readonly Text state, line;
        readonly Image messageBack;
        readonly Vector3[] corners = new Vector3[4];
        readonly Canvas canvas;

        public DockHelpView(DrivingHud hud, UnityAction onMessageClick)
        {
            BuildStrings();
            camera = hud.ReverseViewRect;
            canvas = hud.GetComponent<Canvas>();
            var parent = camera.parent;
            row = Panel("DockReading", parent, out _);
            string[] names = { DockTexts.ToGo, DockTexts.Offset, DockTexts.Angle };
            for (int i = 0; i < 3; i++)
            {
                captions[i] = Label(row, names[i], UiFonts.Default, 18, UiPalette.InkMuted, i / 3f, (i + 0.42f) / 3f, TextAnchor.MiddleRight);
                values[i] = Label(row, "", UiFonts.Strong, 24, UiPalette.Ink, (i + 0.48f) / 3f, (i + 1f) / 3f, TextAnchor.MiddleLeft);
            }
            state = Label(row, "", UiFonts.Strong, 22, UiPalette.Ink, 0f, 1f, TextAnchor.MiddleCenter);
            message = Panel("DockMessage", parent, out messageBack);
            line = Label(message, "", UiFonts.Default, 20, UiPalette.Ink, 0f, 1f, TextAnchor.MiddleCenter);
            messageBack.raycastTarget = true;
            var button = message.gameObject.AddComponent<Button>();
            button.targetGraphic = messageBack;
            button.onClick.AddListener(onMessageClick);
            UiFocus.PointerOnly(button);
            Hide();
        }

        static void BuildStrings()
        {
            if (s_Metres != null) return;
            var pl = CultureInfo.GetCultureInfo("pl-PL");
            var m = new string[MaxTenths + 1];
            s_Left = new string[MaxTenths + 1];
            s_Right = new string[MaxTenths + 1];
            for (int i = 0; i <= MaxTenths; i++)
            {
                m[i] = (i / 10f).ToString("F1", pl) + " m";
                s_Left[i] = "← " + m[i];
                s_Right[i] = "→ " + m[i];
            }
            s_Degrees = new string[181];
            for (int i = 0; i <= 180; i++) s_Degrees[i] = i.ToString(CultureInfo.InvariantCulture) + "°";
            s_Metres = m;
        }

        public void Hide()
        {
            Set(row, false);
            Set(message, false);
        }

        /// <summary>Follows the camera picture (its place depends on the screen).</summary>
        public void Place()
        {
            var r = camera.rect;
            var at = camera.anchoredPosition;   // bottom left corner, HUD layout convention
            float x = at.x;
            Fit(row, new Vector2(x, at.y - RowH), new Vector2(r.width, RowH));
            float below = camera.gameObject.activeInHierarchy ? at.y - (row.gameObject.activeSelf ? RowH + Gap : Gap) : at.y + r.height - Gap;
            Fit(message, new Vector2(x, below - MessageH), new Vector2(r.width, MessageH));
        }

        static void Fit(RectTransform rt, Vector2 bottomLeft, Vector2 size)
        {
            if (rt.anchoredPosition != bottomLeft) rt.anchoredPosition = bottomLeft;
            if (rt.sizeDelta != size) rt.sizeDelta = size;
        }

        public void HideReading() => Set(row, false);

        /// <summary>Numbers. The arrow shows, in the picture above, where the trailer rear has to go.</summary>
        public void ShowReading(double toGoM, double rearOffsetM, double angleDeg)
        {
            Set(row, true);
            Write(state, "");
            Caption(true);
            int go = Tenths(toGoM), off = Tenths(System.Math.Abs(rearOffsetM));
            Write(values[0], toGoM * 10 > MaxTenths ? FarText : s_Metres[go]);
            // The camera looks back at the dock: its +X is on the left of the picture.
            Write(values[1], off < 2 ? s_Metres[off] : rearOffsetM > 0 ? s_Right[off] : s_Left[off]);
            Write(values[2], s_Degrees[Mathf.Clamp((int)System.Math.Round(System.Math.Abs(angleDeg)), 0, 180)]);
        }

        /// <summary>One sentence instead of the numbers. Pass constants.</summary>
        public void ShowState(string text, bool good)
        {
            Set(row, true);
            Caption(false);
            for (int i = 0; i < 3; i++) Write(values[i], "");
            Write(state, text);
            var c = good ? UiPalette.TellGreen : UiPalette.Accent;
            if (state.color != c) state.color = c;
        }

        public void ShowMessage(string text, bool good)
        {
            Set(message, text != null);
            if (text == null) return;
            Write(line, text);
            var c = good ? UiPalette.TellGreen : UiPalette.Ink;
            if (line.color != c) line.color = c;
        }

        /// <summary>Lowest visible edge as a fraction of the screen height from the top, 0 = nothing shown.</summary>
        public float BottomFraction()
        {
            var last = message.gameObject.activeInHierarchy ? message : row.gameObject.activeInHierarchy ? row
                : camera.gameObject.activeInHierarchy ? camera : null;
            if (last == null) return 0f;
            last.GetWorldCorners(corners);
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            float y = RectTransformUtility.WorldToScreenPoint(cam, corners[0]).y;
            float h = cam != null ? cam.pixelHeight : Screen.height;
            return h > 0f ? Mathf.Clamp01(1f - y / h) : 0f;
        }

        static int Tenths(double metres) => Mathf.Clamp((int)System.Math.Round(metres * 10), 0, MaxTenths);

        void Caption(bool on)
        {
            for (int i = 0; i < 3; i++) if (captions[i].enabled != on) captions[i].enabled = on;
        }

        static void Write(Text t, string value) { if (!ReferenceEquals(t.text, value)) t.text = value; }
        static void Set(RectTransform rt, bool on) { if (rt != null && rt.gameObject.activeSelf != on) rt.gameObject.SetActive(on); }

        static RectTransform Panel(string name, Transform parent, out Image image)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            image = go.AddComponent<Image>();
            image.color = UiPalette.HudPanel;
            image.raycastTarget = false;
            return rt;
        }

        static Text Label(RectTransform parent, string text, Font font, int size, Color color, float x0, float x1, TextAnchor align)
        {
            var go = new GameObject("Text", typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(x0, 0f);
            rt.anchorMax = new Vector2(x1, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
