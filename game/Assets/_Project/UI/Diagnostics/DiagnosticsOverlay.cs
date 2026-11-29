using System.Globalization;
using System.Text;
using Game.Controls;
using Game.Core;
using Game.Platform;
using Game.Rendering;
using Game.Telemetry;
using Game.UI.Layout;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Diagnostics overlay (uGUI, built in code — no prefab to keep in sync). Canvas is
    /// Screen Space - Camera so the editor visual-QA runner can capture it with Camera.Render.
    /// Layout stays inside Screen.safeArea (camera cutout / rounded corners).
    /// ADR 0276: the panel and the buttons are placed by <see cref="MenuOverlayLayout"/> together with the start menu
    /// (<see cref="MenuOverlayBoard"/>) - nothing covers the menu title or its buttons; without a menu the historic
    /// place (panel top-left, buttons top-right) is kept.
    /// int-ui-s23 §7 p.3: on a monitor the overlay is hidden by default (a developer tool, not part of the game's look);
    /// F3 shows / hides it, launch argument <c>-diag on|off</c> forces it. Phones keep it shown. Colours from
    /// <see cref="UiPalette"/> like the settings screen (matte panel, warm white text, flat buttons).
    /// </summary>
    public sealed class DiagnosticsOverlay : MonoBehaviour
    {
        const float RefreshInterval = 0.5f;
        const int FontSize = 30;
        const int ButtonFontSize = 24;
        static readonly Color k_PanelColor = UiPalette.HudPanel;
        static readonly Color k_TextColor = UiPalette.Ink;
        static readonly Color k_ButtonColor = UiPalette.Button;

        /// <summary>Launch argument: <c>-diag on</c> / <c>-diag off</c> (any form factor).</summary>
        public const string LaunchArg = "diag";

        /// <summary>Pure (tests): is the overlay shown? <paramref name="forced"/> = launch argument or F3 toggle (null = none).
        /// Default: hidden on a monitor, shown on a touch device.</summary>
        public static bool ResolveVisible(bool desktop, bool? forced) => forced ?? !desktop;

        bool? m_Forced;
        bool m_Visible = true;

        /// <summary>The overlay is drawn and takes part in the shared menu layout (tests).</summary>
        public bool Visible => m_Visible;

        /// <summary>Shows / hides the whole overlay; overrides the form-factor default for this session (F3, tests).</summary>
        public void SetVisible(bool visible) { m_Forced = visible; ApplyVisibility(); }

        void ApplyVisibility()
        {
            bool v = ResolveVisible(m_View != null && m_View.Desktop, m_Forced);
            if (v == m_Visible && m_Canvas != null && m_Canvas.enabled == v) return;
            m_Visible = v;
            if (m_Canvas != null) m_Canvas.enabled = v;   // also stops the button raycasts
            m_LayoutApplied = false;
            ApplyLayout();
        }

        IPlatformServices m_Platform;
        DiagnosticsSampler m_Sampler;
        Canvas m_Canvas;
        RectTransform m_SafeArea;
        GameObject m_Panel;
        RectTransform m_PanelRt;
        readonly RectTransform[] m_ButtonRts = new RectTransform[MenuOverlayLayout.ButtonCount];
        bool m_UserShowPanel = true;
        MenuOverlayResult m_AppliedLayout;
        bool m_LayoutApplied;
        Text m_Body;
        Text m_FpsButtonLabel;
        Text m_TierButtonLabel;
        Text m_HideButtonLabel;
        UiViewport m_View;
        float m_NextRefresh;
        string m_Header;
        readonly StringBuilder m_Sb = new StringBuilder(1024);
        int m_LastFpsTarget = int.MinValue;
        int m_LastTierLevel = int.MinValue;
        string m_LastBody;
        bool? m_LastHideLabel;

        public static DiagnosticsOverlay Create(Camera camera, IPlatformServices platform, DiagnosticsSampler sampler)
        {
            var go = new GameObject("DiagnosticsOverlay");
            var overlay = go.AddComponent<DiagnosticsOverlay>();
            overlay.m_Platform = platform;
            overlay.m_Sampler = sampler;
            string arg = platform?.GetLaunchArgument(LaunchArg);
            if (arg != null) overlay.m_Forced = !(arg == "off" || arg == "0" || arg == "false");
            overlay.Build(camera);
            overlay.RefreshNow();
            return overlay;
        }

        /// <summary>Editor capture only: lay out against a fake safe area (normalized 0..1).</summary>
        public void OverrideSafeAreaNormalized(Rect normalized)
        {
            m_View.OverrideSafeAreaNormalized(normalized);
            m_View.Refresh();
        }

        /// <summary>Tests / captures: lay out for a screen of the given form factor (ADR 0265 / 0276), like <c>BootMenu.OverrideScreen</c>.</summary>
        public void OverrideScreen(Vector2 pixelSize, Rect safeAreaPx, float dpi, bool desktop)
        {
            m_View.OverrideScreen(pixelSize, safeAreaPx, dpi, desktop);
            m_View.Refresh();
            m_LayoutApplied = false;
            ApplyLayout();
            ApplyVisibility();
        }

        /// <summary>The text panel (null before Build; tests).</summary>
        public RectTransform PanelRect => m_PanelRt;

        /// <summary>The three buttons (tests).</summary>
        public RectTransform ButtonRect(int index) => m_ButtonRts[index];

        /// <summary>Layout last applied (ADR 0276; tests).</summary>
        public MenuOverlayResult AppliedLayout => m_AppliedLayout;

        void Build(Camera camera)
        {
            m_Canvas = gameObject.AddComponent<Canvas>();
            m_Canvas.renderMode = RenderMode.ScreenSpaceCamera;
            m_Canvas.worldCamera = camera;
            m_Canvas.planeDistance = camera != null ? Mathf.Max(camera.nearClipPlane * 2f, 0.5f) : 1f;
            m_Canvas.sortingOrder = 1000;
            gameObject.AddComponent<GraphicRaycaster>();

            var font = UiFonts.Default;

            m_View = new UiViewport(m_Canvas);   // scale by the shorter side / DPI + safe area (ADR 0079)
            m_SafeArea = m_View.SafeArea;

            // Text panel: top-left of the safe area unless the start menu needs the room (ADR 0276, ApplyLayout).
            var panelRt = NewRect("Panel", m_SafeArea);
            m_Panel = panelRt.gameObject;
            m_PanelRt = panelRt;
            panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0f, 1f);
            var bg = m_Panel.AddComponent<Image>();
            bg.color = k_PanelColor;
            bg.raycastTarget = false;
            var layout = m_Panel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 16, 16);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var fitter = m_Panel.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var bodyRt = NewRect("Body", panelRt);
            m_Body = bodyRt.gameObject.AddComponent<Text>();
            m_Body.font = font;
            m_Body.fontSize = FontSize;
            m_Body.lineSpacing = 1.1f;
            m_Body.color = k_TextColor;
            m_Body.alignment = TextAnchor.UpperLeft;
            m_Body.horizontalOverflow = HorizontalWrapMode.Overflow;
            m_Body.verticalOverflow = VerticalWrapMode.Overflow;
            m_Body.raycastTarget = false;

            // Buttons: a column top-right, or a column / row in another right-hand corner while the start menu is open
            // (ADR 0276). Each button is placed by ApplyLayout (no layout group: the arrangement changes).
            var buttons = NewRect("Buttons", m_SafeArea);
            buttons.anchorMin = Vector2.zero; buttons.anchorMax = Vector2.one;
            buttons.offsetMin = buttons.offsetMax = Vector2.zero;

            m_FpsButtonLabel = NewButton(buttons, font, "FpsButton", () => { QualityTiers.ToggleFrameRate(); RefreshNow(); });
            m_TierButtonLabel = NewButton(buttons, font, "TierButton", () => { QualityTiers.Next(); RefreshNow(); });
            m_HideButtonLabel = NewButton(buttons, font, "HideButton", () => { m_UserShowPanel = !m_UserShowPanel; ApplyLayout(); RefreshNow(); });
            for (int i = 0; i < m_ButtonRts.Length; i++) m_ButtonRts[i] = (RectTransform)buttons.GetChild(i);

            EnsureEventSystem();

            m_Header = BuildHeader();
            m_View.Refresh();
            ApplyLayout();
            ApplyVisibility();
        }

        void OnEnable() { MenuOverlayBoard.OverlayActive = true; m_LayoutApplied = false; }

        void OnDisable() => MenuOverlayBoard.OverlayActive = false;

        /// <summary>ADR 0276: publish the panel state, solve the shared layout with the start menu and apply it when it
        /// changed. Allocation-free (structs, cached RectTransforms); runs every frame.</summary>
        void ApplyLayout()
        {
            if (m_PanelRt == null) return;
            MenuOverlayBoard.OverlayActive = isActiveAndEnabled && m_Visible;   // hidden: the menu keeps its centred place
            MenuOverlayBoard.PanelShown = m_UserShowPanel;
            if (m_Panel.activeSelf)
                MenuOverlayBoard.PanelSize = MenuOverlayLayout.ReservePanel(MenuOverlayBoard.PanelSize, m_PanelRt.rect.size);
            MenuOverlayBoard.Solve(m_View.SizeUnits, out var r);
            if (m_LayoutApplied && r.SameAs(m_AppliedLayout)) return;
            bool first = !m_LayoutApplied;
            bool wasShown = m_AppliedLayout.Panel != OverlayPanelPlace.Collapsed;
            m_LayoutApplied = true;
            m_AppliedLayout = r;

            bool show = r.Panel != OverlayPanelPlace.Collapsed;
            // Only a change of the show state toggles the panel (a re-layout after a resize keeps whatever else set it).
            if ((first || show != wasShown) && m_Panel.activeSelf != show) m_Panel.SetActive(show);
            if (show)
            {
                bool top = r.Panel == OverlayPanelPlace.TopLeft;
                m_PanelRt.pivot = new Vector2(0f, top ? 1f : 0f);
                m_PanelRt.anchoredPosition = new Vector2(r.PanelRect.xMin, top ? r.PanelRect.yMax : r.PanelRect.yMin);
            }
            for (int i = 0; i < m_ButtonRts.Length; i++)
            {
                var b = MenuOverlayLayout.ButtonRect(r.Buttons, r.ButtonsRect, MenuOverlayBoard.ButtonSize, MenuOverlayBoard.ButtonSpacing, i);
                var rt = m_ButtonRts[i];
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = Vector2.zero;
                rt.anchoredPosition = b.position;
                rt.sizeDelta = b.size;
            }
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static Text NewButton(RectTransform parent, Font font, string name, UnityEngine.Events.UnityAction onClick)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = k_ButtonColor;
            rt.sizeDelta = MenuOverlayBoard.ButtonSize;   // placed by ApplyLayout (ADR 0276)
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.onClick.AddListener(onClick);

            var labelRt = NewRect("Label", rt);
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = labelRt.offsetMax = Vector2.zero;
            var label = labelRt.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = ButtonFontSize;
            label.color = k_TextColor;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        static string BuildHeader()
        {
            var b = BuildInfo.Current;
            var sb = new StringBuilder(512);
            sb.Append("KAMION ").Append(b.IdentityLabel);   // ADR 0276: git sha + content hash of the player data
            if (b.development) sb.Append(" · wersja deweloperska");
            sb.Append("  ·  Unity ").Append(b.unityVersion).Append('\n');
            sb.Append("Urządzenie: ").Append(SystemInfo.deviceModel)
              .Append("  ·  RAM ").Append(SystemInfo.systemMemorySize).Append(" MB")
              .Append("  ·  CPU ").Append(SystemInfo.processorCount).Append(" rdzeni\n");
            sb.Append("GPU: ").Append(SystemInfo.graphicsDeviceName)
              .Append("  ·  ").Append(SystemInfo.graphicsDeviceVersion)
              .Append("  ·  VRAM ").Append(SystemInfo.graphicsMemorySize).Append(" MB");
            return sb.ToString();
        }

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) SetVisible(!m_Visible);
            if (m_View.Refresh()) ApplyVisibility();   // form factor settles after Build (ui_touch, D85): follow it
            ApplyLayout();
            if (!m_Visible) return;   // nothing to sample for a hidden panel
            if (Time.unscaledTime >= m_NextRefresh) RefreshNow();
        }

        public void RefreshNow()
        {
            m_NextRefresh = Time.unscaledTime + RefreshInterval;
            if (m_Body == null) return;
            m_View.Refresh();
            var ci = CultureInfo.GetCultureInfo("pl-PL");
            int targetFps = Application.targetFrameRate;
            // Button labels update only when the displayed value changes (they allocated a formatted string every 0.5 s before, even with the panel hidden).
            if (targetFps != m_LastFpsTarget)
            {
                m_LastFpsTarget = targetFps;
                m_FpsButtonLabel.text = targetFps > 0 ? "Cel: " + targetFps + " FPS" : "Cel: auto";
            }
            // QualityTiers.Current reads QualitySettings.names (a new array each call): gate on the level index instead.
            int tierLevel = QualitySettings.GetQualityLevel();
            if (m_LastTierLevel != tierLevel)
            {
                m_LastTierLevel = tierLevel;
                m_TierButtonLabel.text = "Jakość: " + Settings.PcSettingsTexts.GraphicsTierLabel(QualityTiers.Current);
            }
            bool hidden = !m_UserShowPanel;
            if (m_LastHideLabel != hidden)
            {
                m_LastHideLabel = hidden;
                m_HideButtonLabel.text = hidden ? "Diagnostyka" : "Ukryj";
            }
            if (!m_Panel.activeSelf) return;

            var snap = m_Sampler != null ? m_Sampler.Snapshot : default;
            var f = snap.Frames;
            var sb = m_Sb;
            sb.Clear();
            sb.Append(m_Header).Append('\n');
            sb.Append("Ekran: ").Append(Screen.width).Append('×').Append(Screen.height)
              .Append(" · ").Append(Screen.currentResolution.refreshRateRatio.value.ToString("F0", ci)).Append(" Hz")
              .Append("  ·  obszar bezpieczny ").Append(Screen.safeArea.width.ToString("F0", ci)).Append('×').Append(Screen.safeArea.height.ToString("F0", ci))
              .Append("  ·  jakość ").Append(Settings.PcSettingsTexts.GraphicsTierLabel(QualityTiers.Current))
              .Append("  ·  cel ").Append(targetFps > 0 ? targetFps.ToString(ci) : "auto").Append(" FPS\n");
            if (f.Samples > 0)
            {
                sb.Append("FPS ").Append(f.MeanFps.ToString("F1", ci))
                  .Append("   klatka p50 ").Append(f.P50Ms.ToString("F1", ci))
                  .Append(" · p95 ").Append(f.P95Ms.ToString("F1", ci))
                  .Append(" · p99 ").Append(f.P99Ms.ToString("F1", ci))
                  .Append(" ms  (").Append(f.Samples).Append(" klatek)\n");
            }
            else
            {
                sb.Append("FPS —   klatka p50 — · p95 — · p99 — ms\n");
            }
            sb.Append("Akumulator ").Append(snap.BatteryTempC.HasValue ? snap.BatteryTempC.Value.ToString("F1", ci) + " °C" : "brak danych")
              .Append("  ·  stan termiczny: ").Append(snap.ThermalStatus switch
              {
                  0 => "normalny", 1 => "lekki", 2 => "umiarkowany", 3 => "poważny",
                  4 => "krytyczny", 5 => "awaryjny", 6 => "wyłączenie",
                  _ => "brak danych"
              })
              .Append("  ·  wskaźnik termiczny ").Append(snap.ThermalHeadroom.HasValue ? snap.ThermalHeadroom.Value.ToString("F2", ci) : "brak danych").Append('\n');
            sb.Append("Pamięć PSS: ").Append(snap.PssKb.HasValue ? (snap.PssKb.Value / 1024).ToString(ci) + " MB" : "brak danych")
              .Append("  ·  Unity: zajęte ").Append((snap.UnityAllocatedBytes >> 20).ToString(ci))
              .Append(" / zarezerwowane ").Append((snap.UnityReservedBytes >> 20).ToString(ci)).Append(" MB")
              .Append("  ·  sesja ").Append(snap.SessionSeconds.ToString("F0", ci)).Append(" s");
            if (!SbEquals(sb, m_LastBody)) { m_LastBody = sb.ToString(); m_Body.text = m_LastBody; }
        }

        /// <summary>Char-by-char comparison of a StringBuilder with a string — no allocation; Text.text is set only when the displayed content changed.</summary>
        static bool SbEquals(StringBuilder sb, string s)
        {
            if (s == null || sb.Length != s.Length) return false;
            for (int i = 0; i < sb.Length; i++) if (sb[i] != s[i]) return false;
            return true;
        }
    }
}
