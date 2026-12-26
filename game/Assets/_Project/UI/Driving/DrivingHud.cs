using System;
using System.Globalization;
using System.Text;
using Game.Cameras;
using Game.Controls;
using Game.Rendering;
using Game.Telemetry;
using Game.UI.CabDisplays;
using Game.UI.Layout;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.UI.Driving
{
    /// <summary>Everything the driving HUD talks to. Any field may be null (visual-QA preview).</summary>
    public sealed class DrivingHudContext
    {
        public VehicleBody Vehicle;
        public TouchSteeringWheel Wheel;
        public TouchControls Touch;
        public GyroSteering Gyro;
        public CameraRig Rig;
        /// <summary>D90 / ADR 0294: camera mode when there is no rig (visual-QA renders of cab / exterior control cameras).</summary>
        public Func<CameraMode> CameraModeOverride;

        /// <summary>The HUD is drawn over the driver's-eye view (D90: the speed / gear / air strip hides there, the dash cluster
        /// is the speedometer). Rig mode first, then <see cref="CameraModeOverride"/>; neither = not the cab.</summary>
        public bool IsCabView => HudVisibility.IsCabView(Rig != null ? Rig.mode == CameraMode.Cab : (bool?)null,
            CameraModeOverride != null ? CameraModeOverride() == CameraMode.Cab : (bool?)null);
        public VehicleTelemetryRecorder Recorder;
        public DiagnosticsSampler Sampler;
        public DriverInputMixer Mixer;
        public Func<bool> IsGyroMode;
        public Action ToggleSteeringMode, ToggleWheelRange, ResetVehicle, OpenMenu, OpenSettings;
        public Func<string> StatusLine;
        /// <summary>Developer diagnostics (status/autopilot/coupling lines) visible at start. Default off; launch argument devhud=1 or the four-finger hold toggles it.</summary>
        public bool DevDiagnostics;

        // ---- Stage 2 (lab actions; the stalk, coupling and landing-gear buttons go through TouchControls) ----
        /// <summary>Respawn: 0 solo (trailer parked in the coupling bay), 1 empty, 2 24 t cargo, 3 40 t gross.</summary>
        public Action<int> Spawn;
        public Func<int> CurrentSpawn;
        public Action ToggleAbsFault;
        public Func<bool> AbsFault;
        /// <summary>Endurance-brake stalk position (0 off, 1 engine brake, 2.. retarder stages) and its maximum.</summary>
        public Func<int> RetarderLever;
        public int RetarderLeverMax = 5;
        /// <summary>Brake-cruise set speed [km/h], 0 = off.</summary>
        public Func<float> BrakeCruiseKmh;
        /// <summary>One line about the trailer (coupled / parked, jaw-to-kingpin guide), empty without a trailer.</summary>
        public Func<string> CouplingStatus;
        /// <summary>Turn-signal lever (0 off, -1 left, +1 right, 2 hazard) and the flasher phase, for the lit buttons.</summary>
        public Func<int> TurnSignalLever;
        public Func<bool> TurnSignalLit;
        /// <summary>Texture of the active reversing camera, or null when the view is hidden.</summary>
        public Func<Texture> ReverseCameraTexture;
        public Func<string> ReverseCameraLabel;
        /// <summary>Main-mirror render textures shown as insets in the cab view (null = hidden).</summary>
        public Func<Texture> LeftMirrorTexture, RightMirrorTexture;
        /// <summary>ADR 0340 addendum: class IV (wide-angle) mirror textures for the lower glass of the monitor mirror heads
        /// (null = the head shows the main glass only).</summary>
        public Func<Texture> LeftWideMirrorTexture, RightWideMirrorTexture;
        /// <summary>ADR 0340 addendum 2: where the cab point each monitor mirror head hangs on (the A-pillar mount of the
        /// modelled mirror arms) is in the view - viewport x, y (0..1 of the frame, may lie outside it), z &gt; 0 in front of
        /// the camera. null = no bracket is drawn (the head alone).</summary>
        public Func<Vector3> LeftMirrorMountViewport, RightMirrorMountViewport;
        public Action ToggleMirrorInsets;
        public Func<bool> MirrorInsets;
    }

    /// <summary>
    /// Driving HUD (uGUI built in code; Screen Space - Camera for visual-QA captures, Overlay at runtime).
    /// Adaptive layout (ADR 0079): every group is a zone placed by <see cref="HudLayout"/> from the safe-area size
    /// in canvas units (<see cref="UiViewport"/>: scale by the shorter side and DPI), solved again whenever the
    /// screen changes (rotation, folding a foldable) or the HUD state changes - zones never overlap, from 1:1 to 21:9.
    /// Left thumb = steering wheel (or gyro calibrate), turn signals above it, endurance-brake stalk (0 / engine
    /// brake / retarder R1–R4) + brake cruise beside it; right thumb = brake + throttle pedals with the gear
    /// selector (R N D, + − A/M, parking brake) beside them; top centre = one truck-style cluster (speed, gear, rpm,
    /// parking brake, ABS / STOP / engine brake / retarder lamps, both service-circuit pressures) flanked by the
    /// mirror insets, with the parking-brake warning and the reversing view below; top right = ONE developer
    /// button whose panel (camera, steering mode, menu, settings, telemetry, record, reset, lab, coupling, landing
    /// gear) drops down and collapses again; top left = telemetry panel (developer).
    /// Calm palette (dark translucent panels, off-white text, muted accent) — no neon, no glass effects.
    /// </summary>
    public sealed partial class DrivingHud : MonoBehaviour
    {
        const int Font = 30, SmallFont = 22;
        static readonly Color k_PedalPanel = new Color(0.06f, 0.065f, 0.07f, 0.97f);
        static readonly Color k_Panel = new Color(0.06f, 0.065f, 0.07f, 0.88f);
        static readonly Color k_Button = new Color(0.16f, 0.17f, 0.18f, 0.95f);
        static readonly Color k_TurnLit = new Color(0.30f, 0.52f, 0.28f, 0.95f);   // ISO 2575 green telltale family
        static readonly Color k_ButtonOn = new Color(0.30f, 0.36f, 0.30f, 0.92f);
        static readonly Color k_Text = new Color(0.95f, 0.95f, 0.91f, 1f);
        static readonly Color k_Muted = new Color(0.70f, 0.70f, 0.67f, 1f);
        static readonly Color k_Amber = new Color(0.95f, 0.66f, 0.18f, 1f);
        static readonly Color k_ParkOn = new Color(0.66f, 0.17f, 0.14f, 0.97f);
        static readonly Color k_Red = new Color(0.86f, 0.25f, 0.20f, 1f);
        static readonly Color k_ThrottleFill = new Color(0.45f, 0.62f, 0.45f, 0.85f);
        static readonly Color k_BrakeFill = new Color(0.72f, 0.30f, 0.26f, 0.85f);

        DrivingHudContext m_Ctx;
        UnityEngine.UI.Text m_WiperModeLabel;
        static readonly string[] k_WiperModes = { "Wycieraczki · wył.", "Wycieraczki · przerywane", "Wycieraczki · 1", "Wycieraczki · 2" };
        Font m_Font;
        RectTransform m_SafeArea;
        UiViewport m_View;
        Canvas m_Canvas;
        HudLayoutInput m_In;
        HudLayoutResult m_L;
        bool m_LayoutValid, m_DevOpen, m_LabOpen;
        RectTransform m_GrabRt;
        bool m_LogGrab;
        RectTransform m_ClusterRt, m_ParkWarnRt, m_ReverseRt, m_DevToggleRt, m_DevPanelRt, m_LabRt, m_TelemetryRt, m_WheelRt, m_GyroRt,
            m_TurnRt, m_StalkRt, m_BrakeRt, m_ThrottleRt, m_GearsRt, m_DevTextRt;
        Text m_DevToggleLabel;
        Image m_DevToggleImage;

        GameObject m_WheelGo, m_GyroGo, m_TelemetryPanel, m_LabPanel, m_ReversePanel;
        Text m_Coupling, m_ReverseLabel, m_LampAbs, m_LampStop, m_LampEb, m_LampRet, m_Air1, m_Air2, m_CruiseLabel, m_AbsFaultLabel;
        Image m_Air1Bar, m_Air2Bar;
        RawImage m_ReverseImage, m_MirrorL, m_MirrorR;
        GameObject m_MirrorLGo, m_MirrorRGo;
        Text m_MirrorInsetLabel;
        readonly Image[] m_StalkCells = new Image[6];
        readonly Image[] m_SpawnBtns = new Image[4];
        Image m_CruiseBtn;
        Image m_TurnLeftBtn, m_TurnRightBtn, m_HazardBtn;
        int m_LastAir1 = int.MinValue, m_LastAir2 = int.MinValue;
        static readonly string[] k_AirStrings = BuildAirStrings();
        static readonly string[] k_CruiseStrings = BuildCruiseStrings();
        const string k_CruiseOff = "Zjazd\nwył.";
        Text m_ParkWarn;
        CanvasGroup m_ParkWarnGroup;
        ParkingBrakeWarningTracker m_ParkWarnTracker;
        float m_LastParkWarnAlpha = -1f;
        Text m_Speed, m_Gear, m_Rpm, m_Park, m_Status, m_Telemetry, m_GyroLabel;
        public string DisplayedSpeedText => m_Speed != null ? m_Speed.text : null;
        Text m_CamLabel, m_SteerLabel, m_TelLabel, m_RecLabel;
        Image m_RpmBar, m_RecImage, m_DriveBtn, m_NeutralBtn, m_ReverseBtn, m_ParkBtn, m_ManualBtn;
        int m_LastSpeed = int.MinValue, m_LastRpmBucket = int.MinValue, m_LastGyroKey = int.MinValue;
        string m_LastGear, m_LastTelemetry;
        string m_TelemetryFilePath, m_TelemetryFileName;
        float m_NextTelemetry;
        readonly StringBuilder m_Sb = new StringBuilder(2048);
        static readonly string[] k_SpeedStrings = BuildNumbers(VehicleBody.MaxHudSpeedKmh + 1);
        static readonly string[] k_RpmStrings = BuildRpmStrings();
        // Gyro label: prebuilt strings for the rounded display value (±90.0° in 0.1 steps) x sensor suffix.
        static readonly string[] k_GyroStrings = BuildGyroStrings();

        /// <summary>Developer diagnostic text (status line, coupling line). Off by default in every build; toggled by launch argument
        /// devhud=1 (context) or by holding four fingers on the screen for 0.8 s.</summary>
        public bool DevDiagnostics { get; private set; }
        float m_MultiTouchSince = -1f;
        bool m_MultiTouchLatched;

        public void SetDevDiagnostics(bool on)
        {
            DevDiagnostics = on;
            if (m_Status != null) m_Status.gameObject.SetActive(on);
            if (m_Coupling != null) m_Coupling.gameObject.SetActive(on && TelemetryVisible);
        }

        void PollDevGesture()
        {
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            int n = 0;
            if (ts != null)
                foreach (var t in ts.touches) if (t.press.isPressed) n++;
            if (n >= 4)
            {
                if (m_MultiTouchSince < 0f) m_MultiTouchSince = Time.unscaledTime;
                else if (!m_MultiTouchLatched && Time.unscaledTime - m_MultiTouchSince >= 0.8f) { m_MultiTouchLatched = true; SetDevDiagnostics(!DevDiagnostics); }
            }
            else { m_MultiTouchSince = -1f; m_MultiTouchLatched = false; }
        }

        public bool TelemetryVisible => m_TelemetryPanel != null && m_TelemetryPanel.activeSelf;

        /// <param name="overlay">Screen Space - Overlay (runtime: always on top, no camera dependency); false = Screen
        /// Space - Camera, needed for visual-QA captures with Camera.Render.</param>
        public static DrivingHud Create(Camera cam, DrivingHudContext ctx, bool overlay = false)
        {
            var go = new GameObject("DrivingHud");
            var hud = go.AddComponent<DrivingHud>();
            hud.m_Ctx = ctx ?? new DrivingHudContext();
            hud.Build(overlay ? null : cam);
            return hud;
        }

        /// <summary>Editor capture only: lay out against a fake safe area (normalized).</summary>
        public void OverrideSafeAreaNormalized(Rect n) { m_View.OverrideSafeAreaNormalized(n); UpdateLayout(); }

        /// <summary>Tests / captures: lay out for a device screen (pixels, safe area in pixels, DPI; 0 = unknown). The
        /// canvas camera must render at the same pixel size. A device screen is a touch screen (ADR 0079).</summary>
        public void OverrideScreen(Vector2 pixelSize, Rect safeAreaPx, float dpi) { m_View.OverrideScreen(pixelSize, safeAreaPx, dpi); UpdateLayout(); }

        /// <summary>Tests / captures: lay out for a screen of the given form factor (ADR 0265: <paramref name="desktop"/> =
        /// monitor without touch controls, 16:9 .. 32:9, 1080p .. 4K).</summary>
        public void OverrideScreen(Vector2 pixelSize, Rect safeAreaPx, float dpi, bool desktop) { m_View.OverrideScreen(pixelSize, safeAreaPx, dpi, desktop); UpdateLayout(); }

        /// <summary>Captures: force the form factor (true = monitor, false = touch, null = <see cref="TouchControlsPolicy"/>).</summary>
        public void OverrideDesktop(bool? desktop) { m_View.OverrideDesktop(desktop); UpdateLayout(); }

        /// <summary>Touch controls (wheel, pedals, gear selector, stalk, turn-signal buttons) on screen in the last layout.</summary>
        public bool TouchControlsShown => m_L.ShowTouchControls;

        public void SetTelemetryVisible(bool on)
        {
            if (m_TelemetryPanel != null) m_TelemetryPanel.SetActive(on);
            // The coupling diagnostics line (kingpin offset, articulation, legs) is telemetry: hidden by default.
            if (m_Coupling != null) m_Coupling.gameObject.SetActive(on && DevDiagnostics);
            RefreshLabels();
            UpdateLayout();
        }

        // ------------------------------------------------------------------ build

        Text m_SaveText;

        public void ShowSaveStatus(string text)
        {
            m_SaveText.text = text ?? "";
            m_SaveText.transform.parent.gameObject.SetActive(text != null);
        }

        void Build(Camera cam)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            m_Canvas = canvas;
            canvas.renderMode = cam != null ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam != null ? Mathf.Max(cam.nearClipPlane * 2f, 0.12f) : 1f;
            canvas.sortingOrder = 900;
            gameObject.AddComponent<GraphicRaycaster>();
            m_Font = UiFonts.Default;

            // Look pad first (behind everything) and full screen, not limited to the safe area.
            var look = Rect("LookPad", transform);
            Stretch(look);
            look.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            var lp = look.gameObject.AddComponent<LookPadWidget>();
            lp.onDrag = d => m_Ctx.Rig?.AddLookDelta(d);
            lp.onZoom = z => m_Ctx.Rig?.AddZoom(z);

            m_View = new UiViewport(canvas);   // scale by the shorter side / DPI + safe area (ADR 0079)
            m_SafeArea = m_View.SafeArea;

            var size = new Vector2(260f, 44f);
            var notice = Panel("Save", m_SafeArea, new Vector2(0.5f, 1f), new Vector2(0, -12f), size);
            m_SaveText = Label(notice, "Text", "", 23, TextAnchor.MiddleCenter, Vector2.zero, size);
            notice.gameObject.SetActive(false);

            BuildCluster();
            BuildCentreColumn();
            BuildTelemetryPanel();
            BuildWheel();
            BuildGyroPanel();
            BuildLeftControls();
            BuildPedalsAndGears();
            BuildDevPanel();
            BuildDevText();
            BuildDesktop();   // ADR 0283: monitor strip + telltale row (DrivingHud.Desktop.cs)
            EnsureEventSystem();
            RefreshLabels();
            RefreshNow();
        }

        /// <summary>Zone root: a rect the layout solver positions (bottom-left anchored in the safe area).</summary>
        RectTransform Zone(string name, Vector2 size)
        {
            var rt = Rect(name, m_SafeArea);
            Place(rt, Vector2.zero, Vector2.zero, size);
            return rt;
        }

        RectTransform ZonePanel(string name, Vector2 size)
        {
            var rt = Zone(name, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = k_Panel;
            img.raycastTarget = false;
            return rt;
        }

        /// <summary>Instrument cluster, one compact panel: speed / gear / parking brake / rpm on top, warning lamps and
        /// both service-circuit pressures in a strip below (a truck display, not two stacked game panels).</summary>
        void BuildCluster()
        {
            var p = ZonePanel("Readout", HudLayout.ClusterSize);
            m_ClusterRt = p;
            m_Speed = Label(p, "Speed", "0", 66, TextAnchor.MiddleRight, new Vector2(8f, 72f), new Vector2(150f, 80f));
            Label(p, "Unit", "km/h", 20, TextAnchor.LowerLeft, new Vector2(166f, 112f), new Vector2(70f, 28f)).color = k_Muted;
            m_Rpm = Label(p, "Rpm", "600 obr/min", 18, TextAnchor.LowerLeft, new Vector2(166f, 80f), new Vector2(130f, 26f));
            m_Rpm.color = k_Muted;
            m_Gear = Label(p, "Gear", "N", 50, TextAnchor.MiddleCenter, new Vector2(290f, 76f), new Vector2(92f, 72f));
            m_Park = Label(p, "Park", "(P)", 30, TextAnchor.MiddleCenter, new Vector2(380f, 80f), new Vector2(56f, 64f));
            m_Park.color = k_Red;
            var barBg = Rect("RpmBg", p);
            Place(barBg, Vector2.zero, new Vector2(12f, 60f), new Vector2(416f, 8f));
            var bbi = barBg.gameObject.AddComponent<Image>(); bbi.color = new Color(1f, 1f, 1f, 0.12f); bbi.raycastTarget = false;
            var bar = Rect("RpmBar", barBg);
            bar.anchorMin = Vector2.zero; bar.anchorMax = new Vector2(0f, 1f); bar.offsetMin = bar.offsetMax = Vector2.zero;
            m_RpmBar = bar.gameObject.AddComponent<Image>();
            m_RpmBar.color = k_Muted; m_RpmBar.raycastTarget = false;
            for (int r = 500; r < 2100; r += 500)
            {
                var tick = Rect("RpmTick" + r, barBg);
                float u = r / 2100f;
                tick.anchorMin = new Vector2(u, -0.4f); tick.anchorMax = new Vector2(u, 1.4f);
                tick.offsetMin = new Vector2(-1f, 0f); tick.offsetMax = new Vector2(1f, 0f);
                var ti = tick.gameObject.AddComponent<Image>(); ti.color = new Color(1f, 1f, 1f, 0.55f); ti.raycastTarget = false;
            }
            // ---- warning strip (bottom 52 units of the cluster)
            var sep = Rect("Separator", p);
            Place(sep, Vector2.zero, new Vector2(12f, 51f), new Vector2(416f, 1f));
            var si = sep.gameObject.AddComponent<Image>(); si.color = new Color(1f, 1f, 1f, 0.10f); si.raycastTarget = false;
            m_LampAbs = Lamp(p, "ABS", 8f);
            m_LampStop = Lamp(p, "STOP", 66f);
            m_LampEb = Lamp(p, "HS", 124f);
            m_LampRet = Lamp(p, "RET", 182f);
            m_Air1 = Label(p, "Air1", "— bar", 18, TextAnchor.MiddleLeft, new Vector2(252f, 16f), new Vector2(86f, 30f));
            m_Air2 = Label(p, "Air2", "— bar", 18, TextAnchor.MiddleLeft, new Vector2(346f, 16f), new Vector2(86f, 30f));
            m_Air1Bar = Bar(p, "Air1Bar", new Vector2(252f, 9f));
            m_Air2Bar = Bar(p, "Air2Bar", new Vector2(346f, 9f));
        }

        /// <summary>Reversing camera picture, the docking help stands under it.</summary>
        public RectTransform ReverseViewRect => m_ReverseRt;

        /// <summary>Under the cluster: parking-brake drive-away warning, reversing view; beside it: the mirror insets.</summary>
        void BuildCentreColumn()
        {
            // P applied, D/R + throttle: red text under the cluster, fades ~1 s after it clears.
            var pw = ZonePanel("ParkWarn", HudLayout.ParkWarnSize);
            m_ParkWarnRt = pw;
            pw.GetComponent<Image>().color = new Color(0.40f, 0.10f, 0.09f, 0.94f);
            m_ParkWarn = Label(pw, "Text", "Hamulec postojowy!", 26, TextAnchor.MiddleCenter, Vector2.zero, HudLayout.ParkWarnSize);
            m_ParkWarnGroup = pw.gameObject.AddComponent<CanvasGroup>();
            m_ParkWarnGroup.alpha = 0f; m_ParkWarnGroup.blocksRaycasts = false; m_ParkWarnGroup.interactable = false;

            m_MirrorL = MirrorInset("MirrorInsetL", out m_MirrorLGo);
            m_MirrorR = MirrorInset("MirrorInsetR", out m_MirrorRGo);

            var rev = ZonePanel("ReverseView", HudLayout.ReverseSize);
            m_ReverseRt = rev;
            var imgRt = Rect("Image", rev);
            imgRt.anchorMin = Vector2.zero; imgRt.anchorMax = Vector2.one; imgRt.offsetMin = new Vector2(5f, 5f); imgRt.offsetMax = new Vector2(-5f, -5f);
            m_ReverseImage = imgRt.gameObject.AddComponent<RawImage>();
            m_ReverseImage.raycastTarget = false;
            var labelBg = Rect("LabelBg", rev);
            Place(labelBg, Vector2.zero, new Vector2(5f, HudLayout.ReverseSize.y - 5f - 30f), new Vector2(300f, 30f));
            var lbi = labelBg.gameObject.AddComponent<Image>();
            lbi.color = k_Panel; lbi.raycastTarget = false;
            m_ReverseLabel = Label(rev, "Label", "KAMERA COFANIA", 17, TextAnchor.MiddleLeft, new Vector2(14f, HudLayout.ReverseSize.y - 5f - 30f), new Vector2(290f, 30f));
            m_ReversePanel = rev.gameObject;
            m_ReversePanel.SetActive(false);
        }

        void BuildTelemetryPanel()
        {
            var p = ZonePanel("Telemetry", new Vector2(HudLayout.TelemetryMaxWidth, 440f));
            m_TelemetryRt = p;
            m_TelemetryPanel = p.gameObject;
            m_Telemetry = Label(p, "Body", "", 20, TextAnchor.UpperLeft, Vector2.zero, Vector2.zero);
            var rt = m_Telemetry.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(14f, 10f); rt.offsetMax = new Vector2(-14f, -10f);
            // The panel width follows the free column: long lines wrap, nothing spills over the cluster or the mirrors.
            m_Telemetry.horizontalOverflow = HorizontalWrapMode.Wrap;
            m_Telemetry.verticalOverflow = VerticalWrapMode.Truncate;
            m_TelemetryPanel.SetActive(false);
        }

        void BuildWheel()
        {
            var root = Zone("SteeringWheel", new Vector2(HudLayout.WheelSize, HudLayout.WheelSize));
            m_WheelRt = root;
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0); // touch target = full square
            var rot = Rect("Rotating", root);
            Stretch(rot);
            var img = rot.gameObject.AddComponent<Image>();
            img.sprite = WheelSprite();
            img.color = new Color(0.55f, 0.58f, 0.60f, 0.34f);   // toned down (visual review r2): a guide, not a disc over the road
            img.raycastTarget = false;
            // Cab-wheel marker (ADR 0135): a thin tick on the rim at the angle the heavy cab wheel has actually reached; the
            // drawing (orange top marker) is the finger command, so the hand-speed lag reads at a glance.
            var colRt = Rect("ColumnMark", root);
            Stretch(colRt);
            var tick = Rect("Tick", colRt);
            tick.anchorMin = tick.anchorMax = new Vector2(0.5f, 1f); tick.pivot = new Vector2(0.5f, 1f);
            tick.sizeDelta = new Vector2(7f, 30f); tick.anchoredPosition = Vector2.zero;
            var tickImg = tick.gameObject.AddComponent<Image>();
            tickImg.color = new Color(k_Text.r, k_Text.g, k_Text.b, 0.8f);
            tickImg.raycastTarget = false;
            // Grab area (ADR 0135): the drag gesture does not need the finger on the drawing, so the touch target also
            // covers the free margin to the safe-area edges left of and below the wheel (no other control is there).
            var grab = Rect("GrabArea", root);
            grab.anchorMin = Vector2.zero; grab.anchorMax = Vector2.one;
            grab.offsetMin = grab.offsetMax = Vector2.zero;   // sized by UpdateLayout (HudLayout.WheelGrabRect)
            m_GrabRt = grab;
            grab.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            grab.SetAsFirstSibling();
            var w = root.gameObject.AddComponent<SteeringWheelWidget>();
            w.wheel = m_Ctx.Wheel;
            w.rotating = rot;
            w.columnMark = colRt;
            m_WheelGo = root.gameObject;
        }

        void BuildGyroPanel()
        {
            var p = ZonePanel("Gyro", HudLayout.GyroSize);
            m_GyroRt = p;
            m_GyroLabel = Label(p, "Tilt", "Przechył", Font, TextAnchor.MiddleCenter, new Vector2(10f, 120f), new Vector2(380f, 100f));
            Button(p, "Calibrate", Vector2.zero, new Vector2(20f, 18f), new Vector2(360f, 88f), 26, () => m_Ctx.Gyro?.Calibrate(), out _).text = "Kalibruj przechył";
            m_GyroGo = p.gameObject;
            m_GyroGo.SetActive(false);
        }

        static readonly string[] k_StalkLabels = { "0", "HS", "R1", "R2", "R3", "R4" };

        /// <summary>Turn signals above the wheel (lit with the flasher; self-cancel like a stalk) and the endurance-brake
        /// stalk + brake cruise beside it.</summary>
        void BuildLeftControls()
        {
            var turn = Zone("TurnSignals", HudLayout.TurnSignalsSize);
            m_TurnRt = turn;
            float th = HudLayout.TurnSignalsSize.y;
            Button(turn, "TurnLeft", Vector2.zero, new Vector2(0f, 0f), new Vector2(124f, th), 30, () => m_Ctx.Touch?.RequestTurnSignal(TurnSignalRequest.Left), out m_TurnLeftBtn).text = "←";
            Button(turn, "Hazard", Vector2.zero, new Vector2(132f, 0f), new Vector2(136f, th), 24, () => m_Ctx.Touch?.RequestTurnSignal(TurnSignalRequest.Hazard), out m_HazardBtn).text = "AWAR.";
            Button(turn, "TurnRight", Vector2.zero, new Vector2(276f, 0f), new Vector2(124f, th), 30, () => m_Ctx.Touch?.RequestTurnSignal(TurnSignalRequest.Right), out m_TurnRightBtn).text = "→";
            // ADR 0151: a sideways thumb slide that starts on the bar (right above the rim) steers instead of being lost.
            if (m_WheelGo != null) turn.gameObject.AddComponent<WheelDragRelay>().target = m_WheelGo.GetComponent<SteeringWheelWidget>();

            var stalk = Zone("Stalk", HudLayout.StalkSize);
            m_StalkRt = stalk;
            float sw = HudLayout.StalkSize.x;
            const float ch = 44f, pitch = 48f;
            for (int i = 0; i < k_StalkLabels.Length; i++)
            {
                int stage = i;
                float y = (k_StalkLabels.Length - 1 - i) * pitch;
                Button(stalk, "Stalk" + k_StalkLabels[i], Vector2.zero, new Vector2(0f, y), new Vector2(sw, ch), 24,
                    () => { if (m_Ctx.Touch != null && m_Ctx.RetarderLever != null) m_Ctx.Touch.RequestRetarderStep(stage - m_Ctx.RetarderLever()); }, out m_StalkCells[i]).text = k_StalkLabels[i];
            }
            float cy = k_StalkLabels.Length * pitch + 4f;
            m_CruiseLabel = Button(stalk, "Cruise", Vector2.zero, new Vector2(0f, cy), new Vector2(sw, 52f), 18,
                () => m_Ctx.Touch?.RequestBrakeCruiseToggle(), out m_CruiseBtn);
            var titleBg = Rect("TitleBg", stalk);
            Place(titleBg, Vector2.zero, new Vector2(0f, cy + 56f), new Vector2(sw, 28f));
            var tbi = titleBg.gameObject.AddComponent<Image>(); tbi.color = k_PedalPanel; tbi.raycastTarget = false;   // legible on any background
            Label(stalk, "Title", "Zwalniacz", 18, TextAnchor.MiddleCenter, new Vector2(0f, cy + 56f), new Vector2(sw, 28f)).color = k_Text;
        }

        /// <summary>Pedals at the right edge, gear selector beside them (R N D / + − A/M, parking brake below): the whole
        /// group stays as low as the throttle pedal instead of stacking two button rows over the road.</summary>
        void BuildPedalsAndGears()
        {
            m_BrakeRt = PedalRect("Brake", HudLayout.BrakeSize, k_BrakeFill, "HAMULEC", v => { if (m_Ctx.Touch != null) m_Ctx.Touch.BrakeRaw = v; });
            m_ThrottleRt = PedalRect("Throttle", HudLayout.ThrottleSize, k_ThrottleFill, "GAZ", v => { if (m_Ctx.Touch != null) m_Ctx.Touch.ThrottleRaw = v; });
            var g = Zone("Gears", HudLayout.GearsSize);
            m_GearsRt = g;
            const float bw = 100f, bh = 76f, pitch = 84f, x2 = 108f;
            float y0 = HudLayout.GearsSize.y - bh;
            Button(g, "R", Vector2.zero, new Vector2(0f, y0), new Vector2(bw, bh), 30, () => m_Ctx.Touch?.RequestSelector(SelectorRequest.Reverse), out m_ReverseBtn).text = "R";
            Button(g, "N", Vector2.zero, new Vector2(0f, y0 - pitch), new Vector2(bw, bh), 30, () => m_Ctx.Touch?.RequestSelector(SelectorRequest.Neutral), out m_NeutralBtn).text = "N";
            Button(g, "D", Vector2.zero, new Vector2(0f, y0 - 2 * pitch), new Vector2(bw, bh), 30, () => m_Ctx.Touch?.RequestSelector(SelectorRequest.Drive), out m_DriveBtn).text = "D";
            Button(g, "ShiftUp", Vector2.zero, new Vector2(x2, y0), new Vector2(bw, bh), 30, () => m_Ctx.Touch?.RequestShift(+1), out _).text = "+";
            Button(g, "ShiftDown", Vector2.zero, new Vector2(x2, y0 - pitch), new Vector2(bw, bh), 30, () => m_Ctx.Touch?.RequestShift(-1), out _).text = "−";
            Button(g, "Manual", Vector2.zero, new Vector2(x2, y0 - 2 * pitch), new Vector2(bw, bh), 30, () => m_Ctx.Touch?.RequestManualToggle(), out m_ManualBtn).text = "A/M";
            Button(g, "Park", Vector2.zero, Vector2.zero, new Vector2(HudLayout.GearsSize.x, bh), 26, () => m_Ctx.Touch?.RequestParkingToggle(), out m_ParkBtn).text = "(P)  <size=17>POSTOJOWY</size>";
        }

        /// <summary>Developer panel (D39: stays in the APK): ONE button top right; the camera / steering / menu / settings /
        /// telemetry / record / reset / lab / coupling / landing-gear buttons drop down under it and collapse again, so
        /// they never sit over the mirrors, the cluster or the road while driving. The lab page (spawn presets, ABS fault,
        /// reversing camera, mirror insets) replaces the grid in the same place.</summary>
        void BuildDevPanel()
        {
            m_DevToggleLabel = Button(m_SafeArea, "DevToggle", Vector2.zero, Vector2.zero, HudLayout.DevToggleSize, 24, () => SetDevPanelOpen(!m_DevOpen), out m_DevToggleImage);
            m_DevToggleRt = (RectTransform)m_DevToggleImage.transform;
            m_DevToggleLabel.text = "Panel";

            const float bw = 200f, bh = 66f, pad = 8f, pitchX = 208f, pitchY = 74f;
            var grid = ZonePanel("DevPanel", HudLayout.DevPanelSize);
            grid.GetComponent<Image>().raycastTarget = true;   // touches on the panel do not turn the camera
            m_DevPanelRt = grid;
            float y0 = HudLayout.DevPanelSize.y - pad - bh;
            Vector2 P(int col, int row) => new Vector2(pad + col * pitchX, y0 - row * pitchY);
            var sz = new Vector2(bw, bh);
            m_CamLabel = Button(grid, "Camera", Vector2.zero, P(0, 0), sz, 24, () => { m_Ctx.Rig?.NextMode(); RefreshLabels(); }, out _);
            m_SteerLabel = Button(grid, "SteerMode", Vector2.zero, P(1, 0), sz, 24, () => { m_Ctx.ToggleSteeringMode?.Invoke(); RefreshLabels(); }, out _);
            Button(grid, "Menu", Vector2.zero, P(0, 1), sz, 24, () => { SetDevPanelOpen(false); m_Ctx.OpenMenu?.Invoke(); }, out _).text = "Pauza";
            Button(grid, "Settings", Vector2.zero, P(1, 1), sz, 24, () => { SetDevPanelOpen(false); m_Ctx.OpenSettings?.Invoke(); }, out _).text = "Ustawienia";
            m_TelLabel = Button(grid, "Telemetry", Vector2.zero, P(0, 2), sz, 24, () => SetTelemetryVisible(!TelemetryVisible), out _);
            m_RecLabel = Button(grid, "Record", Vector2.zero, P(1, 2), sz, 24, () => { m_Ctx.Recorder?.Toggle(); RefreshLabels(); }, out m_RecImage);
            Button(grid, "Reset", Vector2.zero, P(0, 3), sz, 24, () => m_Ctx.ResetVehicle?.Invoke(), out _).text = "Ustaw na starcie";
            Button(grid, "Lab", Vector2.zero, P(1, 3), sz, 24, () => SetLabOpen(true), out _).text = "Zestaw…";
            Button(grid, "Couple", Vector2.zero, P(0, 4), sz, 24, () => m_Ctx.Touch?.RequestCouplingToggle(), out _).text = "Siodło";
            Button(grid, "Legs", Vector2.zero, P(1, 4), sz, 24, () => m_Ctx.Touch?.RequestLandingGearToggle(), out _).text = "Podpory";

            // ---- lab page (spawn presets, ABS fault, reversing camera, mirror insets)
            var lab = ZonePanel("LabPanel", HudLayout.DevPanelSize);
            lab.GetComponent<Image>().raycastTarget = true;
            m_LabRt = lab;
            float full = HudLayout.DevPanelSize.x - 2 * pad;
            Label(lab, "Title", "Ustaw zestaw na starcie", 20, TextAnchor.MiddleLeft, new Vector2(pad + 4f, HudLayout.DevPanelSize.y - pad - 30f), new Vector2(full, 30f)).color = k_Muted;
            string[] names = { "Solo", "Pusta", "24 t", "40 t" };
            float sbw = (full - 3 * pad) / 4f, ly = HudLayout.DevPanelSize.y - pad - 30f - pad - bh;
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                Button(lab, "Spawn" + i, Vector2.zero, new Vector2(pad + i * (sbw + pad), ly), new Vector2(sbw, bh), 24, () => { m_Ctx.Spawn?.Invoke(idx); SetLabOpen(false); }, out m_SpawnBtns[i]).text = names[i];
            }
            m_AbsFaultLabel = Button(lab, "AbsFault", Vector2.zero, new Vector2(pad, ly - pitchY), sz, 22, () => m_Ctx.ToggleAbsFault?.Invoke(), out _);
            Button(lab, "RevCam", Vector2.zero, new Vector2(pad + pitchX, ly - pitchY), sz, 22, () => m_Ctx.Touch?.RequestReverseCameraToggle(), out _).text = "Kamera cofania";
            m_MirrorInsetLabel = Button(lab, "MirrorInsets", Vector2.zero, new Vector2(pad, ly - 2 * pitchY), new Vector2(full, bh), 22, () => m_Ctx.ToggleMirrorInsets?.Invoke(), out _);
            if (m_Ctx.Vehicle != null)
                m_WiperModeLabel = Button(lab, "Wipers", Vector2.zero, new Vector2(pad, 78f), new Vector2(full, 36f), 22,
                    () => m_Ctx.Vehicle.Wipers.CycleMode(), out _);
            Button(lab, "LabBack", Vector2.zero, new Vector2(pad, pad), new Vector2(full, bh), 24, () => SetLabOpen(false), out _).text = "Wróć";
            m_LabPanel = lab.gameObject;
            m_DevPanelRt.gameObject.SetActive(false);
            m_LabPanel.SetActive(false);
        }

        /// <summary>Developer text (status / autopilot line, coupling line): bottom centre, between the control groups,
        /// over the dashboard - never over the horizon (review r2 #3).</summary>
        void BuildDevText()
        {
            m_DevTextRt = Zone("DevText", new Vector2(480f, HudLayout.DevTextHeight));
            m_Status = Label(m_DevTextRt, "Status", "", 20, TextAnchor.LowerCenter, Vector2.zero, Vector2.zero);
            HalfOf(m_Status.rectTransform, 0.5f, 1f);
            m_Status.color = k_Amber;
            m_Status.horizontalOverflow = HorizontalWrapMode.Wrap;
            m_Status.gameObject.SetActive(m_Ctx.DevDiagnostics);
            DevDiagnostics = m_Ctx.DevDiagnostics;
            m_Coupling = Label(m_DevTextRt, "Coupling", "", 20, TextAnchor.LowerCenter, Vector2.zero, Vector2.zero);
            HalfOf(m_Coupling.rectTransform, 0f, 0.5f);
            m_Coupling.color = k_Muted;
            m_Coupling.horizontalOverflow = HorizontalWrapMode.Wrap;
            m_Coupling.gameObject.SetActive(false);   // shown with the telemetry panel, developer mode only
        }

        /// <summary>
        /// One mirror window (D70) and, on a monitor, the mirror head around it (ADR 0340 + addendum, critic build #10 p.8).
        /// Children of the window in draw order: bracket (strut, tube, mounting foot - ADR 0340 addendum 2), head (moulded
        /// housing, behind the glasses), glass (class II render
        /// texture), film, lip ring, wide-angle pane (class IV glass, film, lip ring). The touch layout shows glass, film
        /// and ring only (ADR 0079 windows unchanged).
        /// </summary>
        sealed class MirrorHead
        {
            public bool Right;
            public RectTransform Window, Strut, Tube, Foot, Head, Glass, Film, Wide, WideGlassRt, WideFilmRt;
            public Image Ring, WideRing, StrutImage, TubeImage, FootImage;
            /// <summary>Head outline below the window when the wide glass is shown [units]; bracket state of the last frame.</summary>
            public float Below;
            public bool Desktop, MountShown;
            public Vector2 MountAt;
            public Vector2 ScreenOrigin;
            public Rect? MountFrame;
            public float MountAlpha = -1f;
            public RawImage FilmImage, WideFilmImage;
            public MirrorGlassImage WideGlass;
            public bool WideShown;
            public Texture WideTexture;
            public float WideTexAspect;
        }

        MirrorHead m_HeadL, m_HeadR;

        /// <summary>True while the monitor mirror heads show their wide-angle (class IV) glasses: the owner of the mirrors
        /// then keeps those cameras rendering (<see cref="RenderTextureMirror.ForceWide"/>).</summary>
        public bool WideMirrorWindows => m_DesktopApplied && m_D.ShowMirrorWide;

        static RectTransform Fill(string name, Transform parent)
        {
            var rt = Rect(name, parent);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Mirror window (main mirror, portrait; D70): convex glass + film + housing (ADR 0340,
        /// <see cref="MirrorGlassImage"/>, <see cref="MirrorWindowArt"/>); image flipped like a mirror.</summary>
        RawImage MirrorInset(string name, out GameObject go)
        {
            var rt = Zone(name, HudLayout.MirrorSize);
            var backing = rt.gameObject.AddComponent<Image>();   // kept for callers that tint the frame; not drawn (the ring is rounded)
            backing.raycastTarget = false; backing.enabled = false;
            bool right = name.EndsWith("R", StringComparison.Ordinal);
            var h = new MirrorHead { Right = right, Window = rt };
            if (right) m_HeadR = h; else m_HeadL = h;

            // bracket to the cab mount, behind the head (laid out per frame from the projected mount: UpdateMirrorMount)
            h.Strut = MirrorBracketPart("BracketStrut", rt, MirrorWindowArt.Tube(), true, out h.StrutImage);
            h.Tube = MirrorBracketPart("BracketTube", rt, MirrorWindowArt.Tube(), true, out h.TubeImage);
            h.Foot = MirrorBracketPart("BracketFoot", rt, MirrorWindowArt.Foot(), false, out h.FootImage);
            h.Head = Fill("Head", rt);
            var head = h.Head.gameObject.AddComponent<Image>();
            head.sprite = MirrorWindowArt.Head(); head.type = Image.Type.Sliced; head.fillCenter = true; head.raycastTarget = false;

            h.Glass = Fill("Image", rt);
            var ri = h.Glass.gameObject.AddComponent<MirrorGlassImage>();
            ri.uvRect = new Rect(1f, 0f, -1f, 1f); // mirror image
            ri.raycastTarget = false;
            h.Film = Fill("Film", rt);
            h.FilmImage = h.Film.gameObject.AddComponent<RawImage>();
            h.FilmImage.uvRect = right ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f);   // not the same smear twice
            h.FilmImage.raycastTarget = false;
            h.Ring = Fill("Housing", rt).gameObject.AddComponent<Image>();
            h.Ring.type = Image.Type.Sliced; h.Ring.fillCenter = true; h.Ring.raycastTarget = false;

            // wide-angle (class IV) glass under the main one, inside the same head
            h.Wide = Rect("Wide", rt);
            h.Wide.anchorMin = Vector2.zero; h.Wide.anchorMax = new Vector2(1f, 0f); h.Wide.pivot = new Vector2(0f, 1f);
            h.WideGlassRt = Fill("Image", h.Wide);
            h.WideGlass = h.WideGlassRt.gameObject.AddComponent<MirrorGlassImage>();
            h.WideGlass.Curvature = MirrorWindowLayout.WideGlassCurvature;
            h.WideGlass.raycastTarget = false;
            h.WideGlass.color = MirrorWindowLayout.GlassTint;
            h.WideFilmRt = Fill("Film", h.Wide);
            var wf = h.WideFilmImage = h.WideFilmRt.gameObject.AddComponent<RawImage>();
            wf.texture = MirrorWindowArt.FilmHead();
            wf.uvRect = right ? new Rect(0f, 0.08f, 1f, 0.5f) : new Rect(1f, 0.08f, -1f, 0.5f);   // lower half of the film, other way round
            wf.raycastTarget = false;
            h.WideRing = Fill("Housing", h.Wide).gameObject.AddComponent<Image>();
            h.WideRing.type = Image.Type.Sliced; h.WideRing.fillCenter = true; h.WideRing.raycastTarget = false;
            h.Wide.gameObject.SetActive(false);

            go = rt.gameObject;
            MirrorHousingStyle(h, false);
            go.SetActive(false);
            return ri;
        }

        static RectTransform MirrorBracketPart(string name, Transform parent, Sprite sprite, bool tube, out Image img)
        {
            var a = Rect(name, parent);
            a.anchorMin = a.anchorMax = Vector2.zero;
            a.pivot = tube ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0.5f);
            img = a.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.raycastTarget = false;
            if (tube) img.type = Image.Type.Sliced;
            else a.sizeDelta = MirrorWindowLayout.MountFoot + 2f * MirrorWindowArt.HeadShadow * Vector2.one;
            a.gameObject.SetActive(false);
            return a;
        }

        /// <summary>Housing and glass inset of a mirror window for the monitor / touch layout (ADR 0340): the monitor gets
        /// the whole head (moulded housing, arms, dirt film with the contrast veil), the touch window the thin ring.</summary>
        static void MirrorHousingStyle(MirrorHead h, bool desktop)
        {
            if (h == null) return;
            float inset = desktop ? Game.Controls.DesktopHudLayout.MirrorBezel : MirrorWindowLayout.TouchFrame;   // glass under the ring's lip
            h.Glass.offsetMin = h.Film.offsetMin = new Vector2(inset, inset);
            h.Glass.offsetMax = h.Film.offsetMax = new Vector2(-inset, -inset);
            h.WideGlassRt.offsetMin = h.WideFilmRt.offsetMin = new Vector2(inset, inset);
            h.WideGlassRt.offsetMax = h.WideFilmRt.offsetMax = new Vector2(-inset, -inset);
            h.Ring.sprite = MirrorWindowArt.Ring(desktop); h.Ring.color = Color.white;
            h.WideRing.sprite = MirrorWindowArt.Ring(true); h.WideRing.color = Color.white;
            h.FilmImage.texture = desktop ? MirrorWindowArt.FilmHead() : MirrorWindowArt.Film();
            h.Glass.GetComponent<MirrorGlassImage>().color = desktop ? MirrorWindowLayout.GlassTint : Color.white;
            h.Head.gameObject.SetActive(desktop);
            h.Desktop = desktop;
            if (!desktop) HideMirrorMount(h);
            if (!desktop) { h.Wide.gameObject.SetActive(false); h.WideShown = false; }
        }

        /// <summary>Monitor: lays the head out around the window - with or without the wide-angle glass (on change only).</summary>
        void LayoutMirrorHead(MirrorHead h, Rect window, Rect wide, bool showWide, bool cabMount)
        {
            float o = MirrorWindowArt.HeadOut + MirrorWindowArt.HeadShadow;
            float below = showWide ? window.yMin - wide.yMin : 0f;
            h.Head.offsetMin = new Vector2(-o, -o - below); h.Head.offsetMax = new Vector2(o, o);
            if (showWide)
            {
                h.Wide.anchoredPosition = new Vector2(0f, -Game.Controls.DesktopHudLayout.MirrorWideGap);
                h.Wide.sizeDelta = new Vector2(0f, wide.height);
            }
            h.WideShown = showWide;
            h.Below = below;
            h.ScreenOrigin = -(m_DContentOrigin + window.min);
            h.MountFrame = cabMount ? new Rect(h.ScreenOrigin, m_DScreenUnits) : (Rect?)null;
            h.MountAlpha = -1f;   // the head changed: lay the bracket out again
        }

        static void HideMirrorMount(MirrorHead h)
        {
            h.MountAt = new Vector2(float.NaN, float.NaN);   // never "unchanged" while hidden
            if (!h.MountShown && h.MountAlpha == 0f) return;
            h.MountShown = false; h.MountAlpha = 0f;
            h.Strut.gameObject.SetActive(false); h.Tube.gameObject.SetActive(false); h.Foot.gameObject.SetActive(false);
        }

        /// <summary>
        /// ADR 0340 addendum 2 (critic day27 set 3: "the arms end in the air"): the bracket between a monitor mirror head
        /// and the cab. The cab mount (<see cref="DrivingHudContext.LeftMirrorMountViewport"/>) is projected into the
        /// window's own units; a tube runs from the head's side to it and a strut from lower on the head to the same
        /// mounting foot (<see cref="MirrorWindowLayout.SolveMount"/>), so the head hangs on the A-pillar wherever the
        /// pillar is in the frame (field of view, window position and size are player settings). ADR 0340 addendum 3:
        /// a pillar beyond the outboard cab-view edge is joined by both shafts through the edge. The viewport and
        /// window share canvas units cached by desktop layout. Updated at a quarter-unit movement threshold.
        /// </summary>
        void UpdateMirrorMount(MirrorHead h, Func<Vector3> src)
        {
            if (h == null) return;
            if (!h.Desktop || src == null || !h.Window.gameObject.activeInHierarchy) { HideMirrorMount(h); return; }
            Vector3 vp = src();
            if (!(vp.z > 0f)) { HideMirrorMount(h); return; }
            Vector2 at = h.ScreenOrigin + Vector2.Scale(vp, m_DScreenUnits);
            Rect wr = h.Window.rect;
            if (h.MountAlpha >= 0f && (at - h.MountAt).sqrMagnitude < 0.0625f) return;
            h.MountAt = at;
            float o = MirrorWindowArt.HeadOut;
            var head = new Rect(-o, -o - h.Below, wr.width + 2f * o, wr.height + h.Below + 2f * o);
            MirrorWindowLayout.SolveMount(head, at, out var m, h.MountFrame, h.Right ? 1 : -1);
            if (!m.Show) { HideMirrorMount(h); return; }
            h.MountShown = true; h.MountAlpha = m.Alpha;
            var tint = new Color(1f, 1f, 1f, m.Alpha);
            PlaceBracketTube(h.Tube, h.TubeImage, m.TubeFrom, m.TubeTo, MirrorWindowLayout.MountTube, tint, true);
            PlaceBracketTube(h.Strut, h.StrutImage, m.StrutFrom, m.StrutTo, MirrorWindowLayout.MountStrut, tint, m.Strut);
            bool foot = m.FootAlpha > 0f;
            if (h.Foot.gameObject.activeSelf != foot) h.Foot.gameObject.SetActive(foot);
            if (!foot) return;
            h.Foot.anchoredPosition = m.Foot;
            h.Foot.localScale = new Vector3(m.Side, 1f, 1f);
            h.FootImage.color = new Color(1f, 1f, 1f, m.Alpha * m.FootAlpha);
        }

        static void PlaceBracketTube(RectTransform rt, Image img, Vector2 from, Vector2 to, float thickness, Color tint, bool on)
        {
            if (rt.gameObject.activeSelf != on) rt.gameObject.SetActive(on);
            if (!on) return;
            float len = MirrorWindowLayout.AimRight(from, to, out float sx, out float deg);
            rt.anchoredPosition = from;
            rt.sizeDelta = new Vector2(len, thickness);
            rt.localScale = new Vector3(sx, 1f, 1f);
            rt.localRotation = Quaternion.Euler(0f, 0f, deg);
            img.color = tint;
        }

        /// <summary>Wide-angle pane on / off and its picture (cropped to the pane, mirrored like the main glass).</summary>
        static void SetWide(MirrorHead h, Func<Texture> src)
        {
            var t = h.WideShown && src != null ? src() : null;
            bool on = t != null;
            if (h.Wide.gameObject.activeSelf != on) h.Wide.gameObject.SetActive(on);
            if (!on) return;
            float ta = t.height > 0 ? t.width / (float)t.height : 1f;
            if (h.WideTexture == t && Mathf.Approximately(h.WideTexAspect, ta)) return;
            h.WideTexture = t; h.WideTexAspect = ta;
            h.WideGlass.texture = t;
            h.WideGlass.uvRect = MirrorWindowLayout.WideCrop(ta, Game.Controls.DesktopHudLayout.MirrorWideAspect);
        }

        // ------------------------------------------------------------------ layout

        /// <summary>Developer panel expanded / collapsed (collapsing also leaves the lab page).</summary>
        public void SetDevPanelOpen(bool open)
        {
            m_DevOpen = open;
            if (!open) m_LabOpen = false;
            m_LayoutValid = false;
            m_DValid = false;
            UpdateLayout();
        }

        public bool DevPanelOpen => m_DevOpen;

        void SetLabOpen(bool open)
        {
            m_LabOpen = open && m_DevOpen;
            m_LayoutValid = false;
            m_DValid = false;
            UpdateLayout();
        }

        /// <summary>The zones as last solved (tests, captures).</summary>
        public HudLayoutResult Layout => m_L;
        /// <summary>Safe-area size in canvas units as last applied.</summary>
        public Vector2 SafeSizeUnits => m_View.SizeUnits;
        public RectTransform SafeAreaRect => m_SafeArea;

        /// <summary>The rect transform that shows layout zone <paramref name="i"/> (see <see cref="HudLayoutResult.Zone"/>).</summary>
        public RectTransform ZoneTransform(int i)
        {
            switch (i)
            {
                case 0: return m_DesktopApplied ? (m_D.ShowStrip ? m_DStrip : m_DTell) : m_ClusterRt;
                case 1: return m_DesktopApplied ? m_DTell : m_ParkWarnRt;
                case 2: return m_ReverseRt;
                case 3: return (RectTransform)m_MirrorLGo.transform;
                case 4: return (RectTransform)m_MirrorRGo.transform;
                case 5: return m_DevToggleRt;
                case 6: return m_LabOpen ? m_LabRt : m_DevPanelRt;
                case 7: return m_TelemetryRt;
                case 8: return m_In.Gyro ? m_GyroRt : m_WheelRt;
                case 9: return m_TurnRt;
                case 10: return m_StalkRt;
                case 11: return m_BrakeRt;
                case 12: return m_ThrottleRt;
                case 13: return m_GearsRt;
                default: return m_DevTextRt;
            }
        }

        /// <summary>Screen rotation, folding / unfolding, split screen: Unity resizes the canvas, the next refresh lays out again.</summary>
        void OnRectTransformDimensionsChange() { m_View?.Invalidate(); }

        /// <summary>Solves and applies the zones when the screen or the HUD state changed. No allocation.</summary>
        void UpdateLayout()
        {
            bool changed = m_View.Refresh();
            if (m_View.Desktop) { UpdateDesktopLayout(changed); return; }   // ADR 0283 (DrivingHud.Desktop.cs)
            if (m_DesktopApplied || !m_DesktopKnown) { ApplyFormFactor(false); changed = true; }
            HudLayoutInput s;
            s.Width = m_View.SizeUnits.x; s.Height = m_View.SizeUnits.y;
            s.HideTouchControls = m_View.Desktop;   // ADR 0265: one source of truth with the canvas scale
            s.Gyro = m_Ctx.IsGyroMode != null && m_Ctx.IsGyroMode();
            s.DevPanelOpen = m_DevOpen;
            s.Telemetry = TelemetryVisible;
            Texture texL = m_Ctx.LeftMirrorTexture != null ? m_Ctx.LeftMirrorTexture() : null;
            Texture texR = m_Ctx.RightMirrorTexture != null ? m_Ctx.RightMirrorTexture() : null;
            s.MirrorLeft = texL != null;
            s.MirrorRight = texR != null;
            Texture texA = texL != null ? texL : texR;
            s.MirrorAspect = texA != null && texA.height > 0 ? texA.width / (float)texA.height : 0f;
            s.ReverseView = m_Ctx.ReverseCameraTexture != null && m_Ctx.ReverseCameraTexture() != null;
            s.DevText = DevDiagnostics;
            if (!changed && m_LayoutValid && s.SameAs(m_In)) return;
            m_In = s; m_LayoutValid = true;
            HudLayout.Solve(s, out m_L);

            SetRect(m_ClusterRt, m_L.Cluster);
            SetRect(m_ParkWarnRt, m_L.ParkWarn);
            SetRect(m_ReverseRt, m_L.ReverseView);
            SetRect((RectTransform)m_MirrorLGo.transform, m_L.MirrorLeft);
            SetRect((RectTransform)m_MirrorRGo.transform, m_L.MirrorRight);
            SetRect(m_DevToggleRt, m_L.DevToggle);
            SetRect(m_DevPanelRt, m_L.DevPanel);
            SetRect(m_LabRt, m_L.DevPanel);
            if (s.Telemetry) SetRect(m_TelemetryRt, m_L.Telemetry);
            SetRect(m_WheelRt, new Rect(m_L.Steering.x, m_L.Steering.y, HudLayout.WheelSize, HudLayout.WheelSize));
            if (m_GrabRt != null && m_L.ShowTouchControls)
            {
                Rect g = HudLayout.WheelGrabRect(m_L, s.Width, s.Height, HudLayout.GrabMarginUnits(m_View.PixelsPerUnit, DeviceDisplay.Dpi));
                m_GrabRt.offsetMin = new Vector2(g.xMin - m_L.Steering.x, g.yMin - m_L.Steering.y);
                m_GrabRt.offsetMax = new Vector2(g.xMax - (m_L.Steering.x + HudLayout.WheelSize), g.yMax - (m_L.Steering.y + HudLayout.WheelSize));
                m_LogGrab = true;
            }
            SetRect(m_GyroRt, new Rect(m_L.Steering.x, m_L.Steering.y, HudLayout.GyroSize.x, HudLayout.GyroSize.y));
            SetRect(m_TurnRt, m_L.TurnSignals);
            SetRect(m_StalkRt, m_L.Stalk);
            SetRect(m_BrakeRt, m_L.Brake);
            SetRect(m_ThrottleRt, m_L.Throttle);
            SetRect(m_GearsRt, m_L.Gears);
            SetRect(m_DevTextRt, m_L.DevText);

            // ADR 0265: touch controls off on a monitor (the wheel / gyro panel follow in RefreshNow).
            bool touch = m_L.ShowTouchControls;
            if (m_TurnRt.gameObject.activeSelf != touch) m_TurnRt.gameObject.SetActive(touch);
            if (m_StalkRt.gameObject.activeSelf != touch) m_StalkRt.gameObject.SetActive(touch);
            if (m_BrakeRt.gameObject.activeSelf != touch) m_BrakeRt.gameObject.SetActive(touch);   // PedalWidget.OnDisable releases the pedal
            if (m_ThrottleRt.gameObject.activeSelf != touch) m_ThrottleRt.gameObject.SetActive(touch);
            if (m_GearsRt.gameObject.activeSelf != touch) m_GearsRt.gameObject.SetActive(touch);

            if (m_LogGrab) { m_LogGrab = false; LogTouchZones(s.Width, s.Height); }

            bool grid = m_DevOpen && !m_LabOpen, lab = m_DevOpen && m_LabOpen;
            if (m_DevPanelRt.gameObject.activeSelf != grid) m_DevPanelRt.gameObject.SetActive(grid);
            if (m_LabPanel.activeSelf != lab) m_LabPanel.SetActive(lab);
            m_DevToggleImage.color = m_DevOpen ? k_ButtonOn : k_Button;
            string tl = m_DevOpen ? "Zamknij" : "Panel";
            if (!ReferenceEquals(m_DevToggleLabel.text, tl)) m_DevToggleLabel.text = tl;
        }

        /// <summary>ADR 0135 r2: one [CONTROLS] line per layout with the touch geometry in screen pixels (safe-area origin
        /// + units x px/unit): wheel drawing, wheel grab area, the look pad (everything else outside the HUD zones).</summary>
        void LogTouchZones(float widthUnits, float heightUnits)
        {
            var ci = CultureInfo.InvariantCulture;
            float ppu = m_View.PixelsPerUnit;
            Rect safe = Screen.safeArea;
            Rect g = HudLayout.WheelGrabRect(m_L, widthUnits, heightUnits, HudLayout.GrabMarginUnits(ppu, DeviceDisplay.Dpi));
            string Px(Rect r) => (safe.x + r.x * ppu).ToString("F0", ci) + "," + (safe.y + r.y * ppu).ToString("F0", ci) + " "
                                 + (r.width * ppu).ToString("F0", ci) + "x" + (r.height * ppu).ToString("F0", ci);
            ControlInputLogger.WriteNoStack("[CONTROLS] touch-zones screen=" + Screen.width + "x" + Screen.height + " safe=" + Px(new Rect(0, 0, safe.width / Mathf.Max(1e-4f, ppu), safe.height / Mathf.Max(1e-4f, ppu)))
                + " ppu=" + ppu.ToString("F3", ci) + " dpi=" + DeviceDisplay.Dpi.ToString("F0", ci)
                + " wheel=" + Px(new Rect(m_L.Steering.x, m_L.Steering.y, HudLayout.WheelSize, HudLayout.WheelSize)) + " grab=" + Px(g)
                + " turn=" + Px(m_L.TurnSignals) + " stalk=" + Px(m_L.Stalk) + " look=rest of screen (px, origin bottom-left; ADR 0135)");
        }

        static void HalfOf(RectTransform rt, float y0, float y1)
        {
            rt.anchorMin = new Vector2(0f, y0); rt.anchorMax = new Vector2(1f, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void SetRect(RectTransform rt, Rect r)
        {
            rt.anchoredPosition = r.position;
            rt.sizeDelta = r.size;
        }

        Text Lamp(RectTransform parent, string text, float x)
        {
            var t = Label(parent, "Lamp" + text, text, 20, TextAnchor.MiddleCenter, new Vector2(x, 6f), new Vector2(56f, 40f));
            t.color = k_LampOff;
            return t;
        }

        Image Bar(RectTransform parent, string name, Vector2 pos)
        {
            var bg = Rect(name + "Bg", parent);
            Place(bg, Vector2.zero, pos, new Vector2(84f, 5f));
            var bgi = bg.gameObject.AddComponent<Image>(); bgi.color = new Color(1f, 1f, 1f, 0.12f); bgi.raycastTarget = false;
            var bar = Rect(name, bg);
            bar.anchorMin = Vector2.zero; bar.anchorMax = new Vector2(0f, 1f); bar.offsetMin = bar.offsetMax = Vector2.zero;
            var img = bar.gameObject.AddComponent<Image>();
            img.color = k_Muted; img.raycastTarget = false;
            return img;
        }

        static string[] BuildCruiseStrings()
        {
            var a = new string[121];
            for (int i = 0; i < a.Length; i++) a[i] = "Zjazd\n" + i.ToString(CultureInfo.InvariantCulture) + " km/h";
            return a;
        }

        static string[] BuildAirStrings()
        {
            // 0.0 .. 15.0 bar in 0.1 steps, prefixed per circuit at use time (no per-frame formatting).
            var a = new string[151];
            var culture = CultureInfo.GetCultureInfo("pl-PL");
            for (int i = 0; i < a.Length; i++) a[i] = (i / 10f).ToString("F1", culture) + " bar";
            return a;
        }

        static readonly Color k_LampOff = new Color(1f, 1f, 1f, 0.16f);
        static readonly Color k_Green = new Color(0.55f, 0.80f, 0.50f, 1f);

        RectTransform PedalRect(string name, Vector2 size, Color fillColor, string label, Action<float> onValue)
        {
            var rt = Zone(name, size);
            rt.gameObject.AddComponent<Image>().color = k_PedalPanel;   // near-opaque: road markings must not show through
            var fill = Rect("Fill", rt);
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(1f, 0f); fill.offsetMin = fill.offsetMax = Vector2.zero;
            var fi = fill.gameObject.AddComponent<Image>();
            fi.color = fillColor; fi.raycastTarget = false;
            for (int i = 1; i < 4; i++)
            {
                var tick = Rect("Tick", rt);
                tick.anchorMin = new Vector2(0f, i / 4f); tick.anchorMax = new Vector2(1f, i / 4f);
                tick.offsetMin = new Vector2(16f, -1f); tick.offsetMax = new Vector2(-16f, 1f);
                var ti = tick.gameObject.AddComponent<Image>(); ti.color = new Color(1, 1, 1, 0.18f); ti.raycastTarget = false;
            }
            var l = Label(rt, "Label", label, SmallFont, TextAnchor.LowerCenter, new Vector2(0f, 0f), new Vector2(size.x, 40f));
            Place((RectTransform)l.transform, new Vector2(0.5f, 0f), new Vector2(-size.x * 0.5f, 10f), new Vector2(size.x, 36f));
            var w = rt.gameObject.AddComponent<PedalWidget>();
            w.fill = fill;
            w.onValue = onValue;
            return rt;
        }

        // ------------------------------------------------------------------ update

        /// <summary>
        /// ADR 0265: a HUD button clicked with the mouse becomes the EventSystem selection, and the pad's A / the Enter key
        /// (UI Submit) would then press it again while driving (Reset, Menu ...). The HUD is pointer-only: its selection is
        /// dropped every frame. No allocation (IsChildOf walks the parents).
        /// </summary>
        void ReleaseHudSelection()
        {
            var es = EventSystem.current;
            if (es == null) return;
            var sel = es.currentSelectedGameObject;
            if (sel != null && sel.transform.IsChildOf(transform)) es.SetSelectedGameObject(null);
        }

        void Update()
        {
            PollDevGesture();
            RefreshNow();
        }

        void OnDestroy()
        {
            Skins.SkinCatalog.Changed -= ApplyStripSkin;
        }

        public void RefreshNow()
        {
            UpdateLayout();
            var v = m_Ctx.Vehicle;
            if (m_WiperModeLabel != null && v != null)
            {
                string label = k_WiperModes[(int)v.Wipers.Mode];
                if (!ReferenceEquals(m_WiperModeLabel.text, label)) m_WiperModeLabel.text = label;
            }
            ReleaseHudSelection();
            bool gyro = m_Ctx.IsGyroMode != null && m_Ctx.IsGyroMode();
            bool touch = m_L.ShowTouchControls;
            bool showWheel = touch && !gyro, showGyro = touch && gyro;
            if (m_WheelGo.activeSelf != showWheel) m_WheelGo.SetActive(showWheel);
            if (m_GyroGo.activeSelf != showGyro) m_GyroGo.SetActive(showGyro);

            int speed = 0; string gear = "N"; float rpm = 600f; bool park = true; float rpmMax = 2100f;
            GearSelector sel = GearSelector.Neutral; bool manual = false;
            if (v != null && v.Initialized)
            {
                var m = v.Model;
                speed = v.HudSpeedKmh;
                rpm = (float)m.Engine.Rpm;
                rpmMax = (float)m.Engine.Def.maxRpm;
                park = v.Input.ParkingBrake;
                sel = v.Input.Selector;
                manual = v.Input.ManualMode;
                gear = GearLabel(sel, manual, m.Amt.Gear);
            }
            if (speed != m_LastSpeed) { m_LastSpeed = speed; m_Speed.text = k_SpeedStrings[speed]; }
            if (!ReferenceEquals(gear, m_LastGear)) { m_LastGear = gear; m_Gear.text = gear; }
            int bucket = Mathf.Clamp(Mathf.RoundToInt(rpm / 50f), 0, k_RpmStrings.Length - 1);
            if (bucket != m_LastRpmBucket)
            {
                m_LastRpmBucket = bucket;
                m_Rpm.text = k_RpmStrings[bucket];   // prebuilt string, no per-frame allocation
                m_RpmBar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(rpm / rpmMax), 1f);
                m_RpmBar.color = rpm > 1900f ? k_Amber : k_Muted;
            }
            if (m_Park.enabled != park) m_Park.enabled = park;
            bool warn = v != null && v.Initialized && v.Model.ParkingBrakeWarning;
            int warnCount = v != null && v.Initialized ? v.Model.ParkingBrakeWarningCount : 0;
            m_ParkWarnTracker.Poll(warn, warnCount, Time.unscaledTime);
            float wa = m_ParkWarnTracker.Alpha;
            if (!Mathf.Approximately(wa, m_LastParkWarnAlpha)) { m_LastParkWarnAlpha = wa; m_ParkWarnGroup.alpha = wa; }
            ApplyMirrorAdjust();
            if (m_DesktopApplied) RefreshDesktop(v, speed, gear, rpm, rpmMax, park);
            m_DriveBtn.color = sel == GearSelector.Drive && !manual ? k_ButtonOn : k_Button;
            m_ManualBtn.color = sel == GearSelector.Drive && manual ? k_ButtonOn : k_Button;
            m_NeutralBtn.color = sel == GearSelector.Neutral ? k_ButtonOn : k_Button;
            m_ReverseBtn.color = sel == GearSelector.Reverse ? k_ButtonOn : k_Button;
            m_ParkBtn.color = park ? k_ParkOn : k_Button;
            if (DevDiagnostics && m_Ctx.StatusLine != null) { var s = m_Ctx.StatusLine(); if (!ReferenceEquals(s, m_Status.text)) m_Status.text = s ?? ""; }
            bool gyroTelemetry = gyro && m_Ctx.Gyro != null;
            if ((gyroTelemetry || TelemetryVisible) && Time.unscaledTime >= m_NextTelemetry)
            {
                m_NextTelemetry = Time.unscaledTime + 0.2f;
                if (gyroTelemetry)
                {
                    // Displayed value is rounded to 0.1°: look up the prebuilt string, update only on change.
                    var g = m_Ctx.Gyro;
                    int key = (Mathf.Clamp(Mathf.RoundToInt(g.RelativeTiltDeg * 10f), -900, 900) + 900) * 2 + (g.HasSensor ? 1 : 0);
                    if (key != m_LastGyroKey) { m_LastGyroKey = key; m_GyroLabel.text = k_GyroStrings[key]; }
                }
                if (TelemetryVisible)
                {
                    BuildTelemetry(m_Sb);
                    if (!m_Sb.ContentEquals(m_LastTelemetry)) { m_LastTelemetry = m_Sb.ToString(); m_Telemetry.text = m_LastTelemetry; }
                }
            }
            if (m_RecImage != null) m_RecImage.color = m_Ctx.Recorder != null && m_Ctx.Recorder.IsRecording ? new Color(0.55f, 0.16f, 0.14f, 0.95f) : k_Button;
            RefreshStage2(v);
        }

        void RefreshStage2(VehicleBody v)
        {
            int lever = m_Ctx.RetarderLever != null ? m_Ctx.RetarderLever() : 0;
            for (int i = 0; i < m_StalkCells.Length; i++) m_StalkCells[i].color = i == lever ? (i == 0 ? k_ButtonOn : new Color(0.42f, 0.36f, 0.20f, 0.95f)) : k_Button;
            int sig = m_Ctx.TurnSignalLever != null ? m_Ctx.TurnSignalLever() : 0;
            bool lit = sig != 0 && m_Ctx.TurnSignalLit != null && m_Ctx.TurnSignalLit();
            m_TurnLeftBtn.color = lit && (sig == -1 || sig == 2) ? k_TurnLit : k_Button;
            m_TurnRightBtn.color = lit && (sig == 1 || sig == 2) ? k_TurnLit : k_Button;
            m_HazardBtn.color = lit && sig == 2 ? k_TurnLit : k_Button;
            float cruise = m_Ctx.BrakeCruiseKmh != null ? m_Ctx.BrakeCruiseKmh() : 0f;
            string cl = cruise > 0f ? k_CruiseStrings[Mathf.Clamp(Mathf.RoundToInt(cruise), 0, k_CruiseStrings.Length - 1)] : k_CruiseOff;
            if (!ReferenceEquals(m_CruiseLabel.text, cl)) m_CruiseLabel.text = cl;
            m_CruiseBtn.color = cruise > 0f ? k_ButtonOn : k_Button;
            int spawn = m_Ctx.CurrentSpawn != null ? m_Ctx.CurrentSpawn() : -1;
            for (int i = 0; i < m_SpawnBtns.Length; i++) m_SpawnBtns[i].color = i == spawn ? k_ButtonOn : k_Button;
            bool fault = m_Ctx.AbsFault != null && m_Ctx.AbsFault();
            string fl = fault ? "ABS: USTERKA" : "ABS: sprawny";
            if (!ReferenceEquals(m_AbsFaultLabel.text, fl)) m_AbsFaultLabel.text = fl;

            bool absActive = false, low = false, eb = false, ret = false;
            double p1 = 0, p2 = 0;
            if (v != null && v.Initialized)
            {
                var m = v.Model;
                absActive = m.Air.AbsAnyActive || (v.Trailer != null && v.Coupled && v.Trailer.Model.Brakes.AbsAnyActive);
                low = m.Air.LowPressureWarning;
                eb = m.Engine.EngineBrakeState > 0.05;
                ret = m.Retarder.Torque > 50;
                p1 = m.Air.Front; p2 = m.Air.Rear;
            }
            m_LampAbs.color = fault || absActive ? k_Amber : k_LampOff;
            m_LampStop.color = low ? k_Red : k_LampOff;
            m_LampEb.color = eb ? k_Green : k_LampOff;
            m_LampRet.color = ret ? k_Green : k_LampOff;
            int i1 = Mathf.Clamp(Mathf.RoundToInt((float)p1 * 10f), 0, 150), i2 = Mathf.Clamp(Mathf.RoundToInt((float)p2 * 10f), 0, 150);
            if (i1 != m_LastAir1) { m_LastAir1 = i1; m_Air1.text = k_AirStrings[i1]; m_Air1Bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(i1 / 130f), 1f); m_Air1Bar.color = low ? k_Red : k_Muted; }
            if (i2 != m_LastAir2) { m_LastAir2 = i2; m_Air2.text = k_AirStrings[i2]; m_Air2Bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(i2 / 130f), 1f); m_Air2Bar.color = low ? k_Red : k_Muted; }

            if (DevDiagnostics && TelemetryVisible && m_Ctx.CouplingStatus != null && Time.unscaledTime >= m_NextCoupling)
            {
                m_NextCoupling = Time.unscaledTime + 0.1f;
                var c = m_Ctx.CouplingStatus();
                if (!ReferenceEquals(c, m_Coupling.text)) m_Coupling.text = c ?? "";
            }
            SetInset(m_MirrorLGo, m_MirrorL, m_Ctx.LeftMirrorTexture, m_L.ShowMirrorLeft);
            SetInset(m_MirrorRGo, m_MirrorR, m_Ctx.RightMirrorTexture, m_L.ShowMirrorRight);
            SetWide(m_HeadL, m_Ctx.LeftWideMirrorTexture);
            SetWide(m_HeadR, m_Ctx.RightWideMirrorTexture);
            var env = EnvironmentLighting.Instance;
            float twilight = env != null ? env.Model?.TwilightFactor ?? 1f : 1f;
            Color filmTint = MirrorWindowArt.FilmTint(twilight);
            m_HeadL.FilmImage.color = m_HeadL.WideFilmImage.color = filmTint;
            m_HeadR.FilmImage.color = m_HeadR.WideFilmImage.color = filmTint;
            UpdateMirrorMount(m_HeadL, m_Ctx.LeftMirrorMountViewport);
            UpdateMirrorMount(m_HeadR, m_Ctx.RightMirrorMountViewport);
            if (m_MirrorInsetLabel != null)
            {
                string ml = m_Ctx.MirrorInsets != null && m_Ctx.MirrorInsets() ? "Okienka lusterek: wł." : "Okienka lusterek: wył.";
                if (!ReferenceEquals(m_MirrorInsetLabel.text, ml)) m_MirrorInsetLabel.text = ml;
            }
            var tex = m_Ctx.ReverseCameraTexture != null ? m_Ctx.ReverseCameraTexture() : null;
            bool show = tex != null;
            if (m_ReversePanel.activeSelf != show) m_ReversePanel.SetActive(show);
            if (show)
            {
                if (m_ReverseImage.texture != tex) m_ReverseImage.texture = tex;
                if (m_Ctx.ReverseCameraLabel != null) { var l = m_Ctx.ReverseCameraLabel(); if (!ReferenceEquals(l, m_ReverseLabel.text)) m_ReverseLabel.text = l; }
            }
        }

        float m_NextCoupling;

        static void SetInset(GameObject go, RawImage img, Func<Texture> src, bool room)
        {
            var t = src != null ? src() : null;
            bool on = t != null && room;   // room: false while a developer overlay uses the inset's place
            if (go.activeSelf != on) go.SetActive(on);
            if (on && img.texture != t) img.texture = t;
        }

        static readonly string[] k_DriveGears = BuildGearLabels("D"), k_ManualGears = BuildGearLabels("M");

        static string GearLabel(GearSelector sel, bool manual, int gear)
        {
            if (sel == GearSelector.Neutral) return "N";
            if (CabDisplayText.HudShowsReverse(sel == GearSelector.Reverse ? 'R' : 'D', gear)) return "R";
            var arr = manual ? k_ManualGears : k_DriveGears;
            return arr[Mathf.Clamp(gear, 0, arr.Length - 1)];
        }

        void BuildTelemetry(StringBuilder sb)
        {
            var ci = CultureInfo.GetCultureInfo("pl-PL");
            sb.Clear();
            var v = m_Ctx.Vehicle;
            if (v == null || !v.Initialized)
            {
                sb.Append("TELEMETRIA (podgląd)\nprędkość —  obroty —  bieg —\nkoła: Fz [kN] · poślizg · kąt znosu · nawierzchnia\nkrok fizyki — µs");
                return;
            }
            var m = v.Model;
            var inp = v.Input;
            sb.Append("TELEMETRIA  t=").AppendNumber(m.Time, "F1", ci).Append(" s\n");
            sb.Append("v ").AppendNumber(v.SpeedKmh, "F1", ci).Append(" km/h   a_x ").AppendNumber(m.LocalAcceleration.z, "F2", ci)
              .Append("  a_y ").AppendNumber(m.LocalAcceleration.x, "F2", ci).Append(" m/s²   obrót ").AppendNumber(m.YawRate * MathUtil.Rad2Deg, "F1", ci).Append(" °/s\n");
            sb.Append("silnik ").AppendNumber(m.Engine.Rpm, "F0", ci).Append(" obr/min  M ").AppendNumber(m.EngineTorque, "F0", ci)
              .Append(" Nm  bieg ").AppendNumber(m.Amt.Gear).Append(' ').Append(m.Amt.State switch
              {
                  Game.Vehicle.Physics.AmtState.Idle => "postój",
                  Game.Vehicle.Physics.AmtState.Launch => "ruszanie",
                  Game.Vehicle.Physics.AmtState.Drive => "jazda",
                  _ => "zmiana biegu"
              }).Append("  sprzęgło ").AppendNumber(m.Amt.ClutchCommand, "F2", ci).Append('\n');
            sb.Append("gaz ").AppendNumber(inp.Throttle, "F2", ci).Append("→").AppendNumber(m.ThrottleDemand, "F2", ci)
              .Append("  hamulec ").AppendNumber(inp.Brake, "F2", ci).Append("→").AppendNumber(m.BrakeDemand, "F2", ci)
              .Append("  skręt ").AppendNumber(inp.Steer, "+0.00;-0.00", ci).Append(" (koło kier. ").AppendNumber(m.Steering.HandwheelDeg, "F0", ci).Append("°)\n");
            sb.Append("powietrze ").AppendNumber(m.Air.Front, "F1", ci).Append('/').AppendNumber(m.Air.Rear, "F1", ci)
              .Append(" bar  postojowy ").AppendNumber(m.ParkingBrakeState, "F2", ci).Append(m.HillHoldActive ? "  HSA" : "")
              .Append("  dźwignia ").AppendNumber(inp.RetarderLever).Append("  HS ").AppendNumber(m.Engine.EngineBrakeTorque, "F0", ci)
              .Append(" Nm  ret ").AppendNumber(m.Retarder.Torque, "F0", ci).Append(" Nm\n");
            if (v.Trailer != null)
            {
                var fw = v.Combination.FifthWheel;
                var tm = v.Trailer.Model;
                sb.Append("naczepa ").AppendNumber(tm.Mass / 1000, "F1", ci).Append(" t  ").Append(fw.Coupled ? HudTexts.TrailerCoupled : HudTexts.TrailerParked)
                  .Append("  przegub ").AppendNumber(fw.Articulation * MathUtil.Rad2Deg, "+0.0;-0.0", ci).Append("°  siodło Fz ")
                  .AppendNumber(fw.KingpinLoadLocal.y / 1000, "F0", ci).Append(" kN Fx ").AppendNumber(fw.KingpinLoadLocal.z / 1000, "F0", ci)
                  .Append(" kN  błąd ").AppendNumber(fw.PositionError * 1000, "F2", ci).Append(" mm\n");
                double tl = 0; foreach (var tw in tm.Wheels) tl += tw.Fz;
                sb.Append("  osie naczepy ").AppendNumber(tl / 1000, "F0", ci).Append(" kN  podpory ").AppendNumber(tm.LandingGearLoad / 1000, "F0", ci)
                  .Append(" kN  zbiornik ").AppendNumber(tm.Brakes.Reservoir, "F1", ci).Append(" bar").Append(tm.Brakes.Emergency ? "  HAM. AWARYJNE" : "")
                  .Append(tm.Brakes.AbsAnyActive ? "  ABS" : "").Append('\n');
            }
            sb.Append("koło    Fz kN   poślizg  znos [°]  ugięcie  nawierzchnia\n");
            var ws = m.Wheels;
            for (int i = 0; i < ws.Length; i++)
            {
                var w = ws[i];
                sb.Append(w.Name).Append(' ', Math.Max(0, 8 - w.Name.Length)).AppendNumber(w.Fz / 1000, "F1", ci, 6)
                  .AppendNumber(w.SlipRatio, "+0.000;-0.000", ci, 9)
                  .AppendNumber(w.SlipAngle * MathUtil.Rad2Deg, "+0.0;-0.0", ci, 7)
                  .AppendNumber(w.Compression * 100, "+0.0;-0.0", ci, 7).Append(" cm  ")
                  .Append(w.Contact ? SurfaceTable.DisplayNamePl(w.SurfaceId) : "brak styku").Append('\n');
            }
            sb.Append("krok fizyki ").AppendNumber(v.LastStepMicros, "F0", ci).Append(" µs (śr. ").AppendNumber(v.AverageStepMicros, "F0", ci).Append(")");
            var s = m_Ctx.Sampler;
            if (s != null && s.Snapshot.Frames.Samples > 0)
            {
                var f = s.Snapshot.Frames;
                sb.Append("   klatka p50 ").AppendNumber(f.P50Ms, "F1", ci).Append(" · p95 ").AppendNumber(f.P95Ms, "F1", ci)
                  .Append(" · p99 ").AppendNumber(f.P99Ms, "F1", ci).Append(" ms");
            }
            sb.Append('\n');
            if (m_Ctx.Mixer != null)
                sb.Append("sterowanie: ").Append(m_Ctx.Mixer.SteeringSource switch
                {
                    "gyro" => "przechył",
                    "route" => "trasa",
                    "koło" => "kierownica dotykowa",
                    _ => m_Ctx.Mixer.SteeringSource
                });
            if (m_Ctx.Recorder != null && m_Ctx.Recorder.IsRecording)
            {
                string path = m_Ctx.Recorder.CurrentFile;
                if (!ReferenceEquals(path, m_TelemetryFilePath))
                {
                    m_TelemetryFilePath = path;
                    m_TelemetryFileName = System.IO.Path.GetFileName(path);
                }
                sb.Append("   Zapis: ").Append(m_TelemetryFileName);
            }
        }

        void RefreshLabels()
        {
            if (m_CamLabel == null) return;
            var mode = m_Ctx.Rig != null ? m_Ctx.Rig.mode : CameraMode.Cab;
            m_CamLabel.text = mode == CameraMode.Cab ? "Kamera: kabina" : mode == CameraMode.Chase ? "Kamera: z tyłu" : "Kamera: orbita";
            bool gyro = m_Ctx.IsGyroMode != null && m_Ctx.IsGyroMode();
            m_SteerLabel.text = gyro ? "Ster.: przechył" : "Kierownica " + (m_Ctx.Wheel != null ? m_Ctx.Wheel.HalfRangeDeg.ToString("F0", CultureInfo.InvariantCulture) + "°" : "");
            m_TelLabel.text = TelemetryVisible ? "Telemetria ✓" : "Telemetria";
            m_RecLabel.text = m_Ctx.Recorder != null && m_Ctx.Recorder.IsRecording ? "Zakończ zapis" : "Zapisz CSV";
        }

        // ------------------------------------------------------------------ helpers

        static string[] BuildNumbers(int n)
        {
            var a = new string[n];
            for (int i = 0; i < n; i++) a[i] = i.ToString(CultureInfo.InvariantCulture);
            return a;
        }

        static string[] BuildGearLabels(string prefix)
        {
            var a = new string[17];
            a[0] = prefix;
            for (int i = 1; i < a.Length; i++) a[i] = prefix + i.ToString(CultureInfo.InvariantCulture);
            return a;
        }

        static string[] BuildRpmStrings()
        {
            // Displayed rpm is quantized to 50 rpm buckets (unchanged): 0 .. 20000 obr/min.
            var a = new string[401];
            for (int i = 0; i < a.Length; i++) a[i] = (i * 50).ToString(CultureInfo.InvariantCulture) + " obr/min";
            return a;
        }

        static string[] BuildGyroStrings()
        {
            // Prebuilt tilt labels in Polish, including the optional missing-sensor suffix.
            // tenth-degrees -900..900 (±90.0° in 0.1 steps) x sensor suffix present/absent.
            var a = new string[1801 * 2];
            var culture = CultureInfo.GetCultureInfo("pl-PL");
            for (int t = -900; t <= 900; t++)
            {
                string num = (t / 10f).ToString("F1", culture);
                a[(t + 900) * 2] = "Przechył: " + num + "°" + "  (brak czujnika)";
                a[(t + 900) * 2 + 1] = "Przechył: " + num + "°";
            }
            return a;
        }

        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Places a rect by its bottom-left corner relative to an anchor point of the parent.</summary>
        static void Place(RectTransform rt, Vector2 anchor, Vector2 bottomLeftFromAnchor, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = bottomLeftFromAnchor;
            rt.sizeDelta = size;
        }

        RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 offsetFromAnchor, Vector2 size)
        {
            var rt = Rect(name, parent);
            // Top anchors place the panel below the anchor point.
            Vector2 bl = offsetFromAnchor;
            if (anchor.y >= 1f) bl.y -= size.y;
            if (Mathf.Approximately(anchor.x, 0.5f)) bl.x -= size.x * 0.5f;
            if (anchor.x >= 1f) bl.x -= size.x;
            Place(rt, anchor, bl, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = k_Panel;
            img.raycastTarget = false;
            return rt;
        }

        Text Label(Transform parent, string name, string text, int size, TextAnchor align, Vector2 bottomLeft, Vector2 box)
        {
            var rt = Rect(name, parent);
            Place(rt, Vector2.zero, bottomLeft, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = m_Font;
            t.fontSize = size;
            t.color = k_Text;
            t.alignment = align;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        Text Button(Transform parent, string name, Vector2 anchor, Vector2 bottomLeft, Vector2 size, int fontSize, UnityEngine.Events.UnityAction onClick, out Image image)
        {
            var rt = Rect(name, parent);
            Place(rt, anchor, bottomLeft, size);
            image = rt.gameObject.AddComponent<Image>();
            image.color = k_Button;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            b.onClick.AddListener(onClick);
            UiFocus.PointerOnly(b);   // ADR 0265: mouse hover frame; never the pad / keyboard selection while driving
            var label = Label(rt, "Label", name, fontSize, TextAnchor.MiddleCenter, Vector2.zero, size);
            return label;
        }

        static void EnsureEventSystem() => UiFocus.EnsureEventSystem();

        static Sprite s_WheelSprite;

        /// <summary>Procedural steering-wheel ring (rim, three spokes, top marker), 256 px.</summary>
        static Sprite WheelSprite()
        {
            if (s_WheelSprite != null) return s_WheelSprite;
            const int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - c, dy = y - c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = 0f;
                a = Mathf.Max(a, Band(r, 110f, 122f));                                   // rim
                a = Mathf.Max(a, Band(r, 0f, 18f));                                      // hub
                if (dy < 6f && Mathf.Abs(dy) < 6f && r < 112f) a = Mathf.Max(a, 1f);    // left/right spokes
                if (dy < 0f && Mathf.Abs(dx) < 6f && r < 112f) a = Mathf.Max(a, 1f);    // bottom spoke
                byte g = 235;
                if (dy > 0f && Mathf.Abs(dx) < 10f && r > 100f && r < 126f) { a = 1f; px[y * n + x] = new Color32(240, 168, 50, 255); continue; } // top marker
                px[y * n + x] = new Color32(g, g, g, (byte)(Mathf.Clamp01(a) * 255));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            s_WheelSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return s_WheelSprite;
        }

        static float Band(float r, float r0, float r1) => Mathf.Clamp01(Mathf.Min(r - r0 + 1f, r1 - r + 1f));
    }
}
