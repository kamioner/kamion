using System;
using System.Collections.Generic;
using Game.Core;
using Game.Rendering;
using Game.UI.Layout;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Start menu (Polish), same flat dark language as the settings panel. Left column: one large button per start
    /// (DrivingLab, routes); right column: time of day, graphics tier, frame-rate cap and the control settings.
    /// Choosing a start logs one <c>[CONTROLS] menu-start ...</c> line with the whole choice.
    /// Scale and safe area: <see cref="UiViewport"/> (ADR 0079) - the 1600-unit block always fits, also on a
    /// near-square foldable screen, and follows rotation / folding.
    /// ADR 0265 (monitor): scale by the window height, 16:9 content on ultrawide (<see cref="UiViewport"/>); mouse and
    /// pad / keyboard navigation with an explicit order (left column top-down, right column top-down, left / right
    /// between the columns), the first start selected and a visible focus frame (<see cref="UiFocus"/>). Only the
    /// look and the navigation changed - the start actions are the same delegates as before.
    /// </summary>
    public sealed class BootMenu : MonoBehaviour
    {
        // ADR 0283: one palette for every menu (Game.Controls.UiPalette, WCAG AA pairs in the ADR).
        static readonly Color k_Panel = Game.Controls.UiPalette.Row;
        static readonly Color k_Button = Game.Controls.UiPalette.Button;
        static readonly Color k_ButtonOn = Game.Controls.UiPalette.SegmentOn;
        static readonly Color k_Text = Game.Controls.UiPalette.Ink;
        static readonly Color k_TextOn = Game.Controls.UiPalette.InkOnLight;
        static readonly Color k_Muted = Game.Controls.UiPalette.InkMuted;
        static readonly Color k_Amber = Game.Controls.UiPalette.Accent;

        const float ColW = 760f, BtnH = 104f, Gap = 16f;

        public StartMenuOptions Options { get; private set; }
        readonly List<Action> m_Refresh = new List<Action>();
        Font m_Font;
        RectTransform m_Safe;
        // ADR 0276: every menu item lives in this block (stretched over the safe area); the block moves vertically so the
        // diagnostics overlay never covers the title or a button (MenuOverlayLayout, shared with DiagnosticsOverlay).
        RectTransform m_Block;
        Rect m_BlockBounds;
        float m_AppliedShift = float.NaN;
        UiViewport m_View;
        // ADR 0265: navigation rows per column (left = starts + region picker, right = options).
        readonly List<List<Selectable[]>> m_Nav = new List<List<Selectable[]>> { new List<Selectable[]>(), new List<Selectable[]>() };
        GameObject m_FirstItem;

        /// <summary>The item selected first (pad / keyboard); tests.</summary>
        public GameObject FirstItem => m_FirstItem;
        /// <summary>Monitor form factor in the last layout (ADR 0265).</summary>
        public bool Desktop => m_View != null && m_View.Desktop;

        /// <summary>The safe-area rect all menu items live in (tests).</summary>
        public RectTransform SafeAreaRect => m_Safe;

        /// <summary>Tests / captures: lay out for a device screen (pixels, safe area in pixels, DPI; 0 = unknown).</summary>
        public void OverrideScreen(Vector2 pixelSize, Rect safeAreaPx, float dpi) { m_View.OverrideScreen(pixelSize, safeAreaPx, dpi); m_View.Refresh(); SyncBackdropPanel(); RefreshFooter(); }

        /// <summary>Tests / captures: lay out for a screen of the given form factor (ADR 0265: monitors 16:9 .. 32:9).</summary>
        public void OverrideScreen(Vector2 pixelSize, Rect safeAreaPx, float dpi, bool desktop) { m_View.OverrideScreen(pixelSize, safeAreaPx, dpi, desktop); m_View.Refresh(); SyncBackdropPanel(); RefreshFooter(); }

        /// <summary>Vertical shift of the menu block applied to make room for the diagnostics overlay (ADR 0276; tests).</summary>
        public float BlockShift => float.IsNaN(m_AppliedShift) ? 0f : m_AppliedShift;
        /// <summary>Bounding box of the menu items before the shift (centre origin, y up, canvas units; tests).</summary>
        public Rect BlockBounds => m_BlockBounds;

        void OnEnable() { if (m_Block != null) PublishBlock(); }

        void OnDisable() => MenuOverlayBoard.MenuActive = false;

        void PublishBlock()
        {
            MenuOverlayBoard.MenuActive = true;
            MenuOverlayBoard.MenuBlock = m_BlockBounds;
        }

        /// <summary>ADR 0276: shift the block as the shared layout says (allocation-free, every frame).</summary>
        void ApplyOverlayLayout()
        {
            if (m_Block == null || m_View == null) return;
            MenuOverlayBoard.Solve(m_View.SizeUnits, out var r);
            if (r.MenuShiftY == m_AppliedShift) return;
            m_AppliedShift = r.MenuShiftY;
            m_Block.anchoredPosition = new Vector2(0f, r.MenuShiftY);
            SyncBackdropPanel();
        }

        void Update()
        {
            if (m_View != null && m_View.Refresh())   // rotation, fold / unfold: scale + safe area follow, the block stays centred
            {
                SyncBackdropPanel();
                RefreshFooter();
            }
            ApplyOverlayLayout();
            UiFocus.RestoreIfLost(this, m_FirstItem);   // ADR 0265: the pad never gets stuck without a selection
        }

        void OnRectTransformDimensionsChange() { m_View?.Invalidate(); }

        /// <summary>Opens the PC settings screen (ADR 0270); null = button hidden (phones).</summary>
        Action m_OpenPcSettings;
        public const string PcSettingsName = "PcSettings";

        /// <summary>Label of the button that opens the attributions / licences screen (<see cref="AboutPanel"/>).</summary>
        public const string AboutLabel = "Informacje";

        /// <summary>Builds the menu. <paramref name="cam"/> null = screen-space overlay; a camera = capture/test.
        /// <paramref name="openAbout"/> null = the menu opens its own <see cref="AboutPanel"/> (screen-space overlay).</summary>
        public static BootMenu Create(Camera cam, StartMenuOptions options, IReadOnlyList<(string label, Action action)> starts, Action openSettings,
                                      Action openAbout = null, IReadOnlyList<BootRegionChoice> regions = null, Action openPcSettings = null)
        {
            var go = new GameObject("BootMenu");
            var menu = go.AddComponent<BootMenu>();
            menu.Options = options;
            menu.m_OpenPcSettings = openPcSettings;
            menu.Build(cam, starts, openSettings, openAbout ?? (() => AboutPanel.Create(null, null)), regions);
            return menu;
        }

        // ---- region picker (ADR 0229): one row "< region >" + start button; regions missing from the APK are greyed out
        /// <summary>PlayerPrefs key of the last launched region id.</summary>
        public const string PrefRegion = "menu.region";
        public const string RegionPrevName = "RegionPrev", RegionNextName = "RegionNext", RegionStartName = "RegionStart";
        public const string RegionStartLabel = "Jedź w tym regionie", RegionMissingLabel = "Region niedostępny w tej wersji gry";
        const string RegionTransitLabel = "Odcinek tylko do przejazdu";
        const string PreviousRegionGroupName = "RegionGroupPrev", NextRegionGroupName = "RegionGroupNext";
        IReadOnlyList<BootRegionChoice> m_Regions;
        int m_RegionIndex = -1;
        readonly List<int> m_RegionGroupStarts = new List<int>();
        readonly Dictionary<int, string> m_LastViewedRegionIds = new Dictionary<int, string>();
        int m_RegionGroupIndex;
        Text m_RegionGroup, m_RegionLabel, m_RegionDetail, m_RegionStartText;
        Button m_RegionStart;

        /// <summary>Index of the region shown in the picker (-1 = no picker).</summary>
        public int RegionIndex => m_RegionIndex;
        public BootRegionChoice CurrentRegion => m_RegionIndex >= 0 ? m_Regions[m_RegionIndex] : default;

        /// <summary>Prefer a saved start, then the first start, then an installed transit tile.</summary>
        public static int InitialRegionIndex(IReadOnlyList<BootRegionChoice> regions, string storedId)
        {
            if (regions == null || regions.Count == 0) return -1;
            int first = -1;
            int firstTransit = -1;
            for (int i = 0; i < regions.Count; i++)
            {
                if (regions[i].NoStart && firstTransit < 0) firstTransit = i;
                if (!regions[i].Available) continue;
                if (regions[i].Id == storedId) return i;
                if (first < 0) first = i;
            }
            return first >= 0 ? first : firstTransit;
        }

        int RegionGroupEnd => m_RegionGroupIndex + 1 < m_RegionGroupStarts.Count
            ? m_RegionGroupStarts[m_RegionGroupIndex + 1] : m_Regions.Count;

        /// <summary>Shows the previous or next region in the selected corridor, including disabled entries.</summary>
        public void StepRegion(int delta)
        {
            if (m_RegionGroupStarts.Count == 0) return;
            int first = m_RegionGroupStarts[m_RegionGroupIndex];
            m_RegionIndex = first + Wrap(m_RegionIndex - first + delta, RegionGroupEnd - first);
            RefreshRegion();
        }

        static int Wrap(int index, int count) => (index % count + count) % count;

        void StepRegionGroup(int delta)
        {
            m_LastViewedRegionIds[m_RegionGroupIndex] = CurrentRegion.Id;
            m_RegionGroupIndex = Wrap(m_RegionGroupIndex + delta, m_RegionGroupStarts.Count);
            m_RegionIndex = RegionIndexOnGroupEntry();
            RefreshRegion();
        }

        int RegionIndexOnGroupEntry()
        {
            int first = m_RegionGroupStarts[m_RegionGroupIndex];
            if (!m_LastViewedRegionIds.TryGetValue(m_RegionGroupIndex, out string viewedId))
                return first;

            int firstAvailable = -1;
            int end = RegionGroupEnd;
            for (int i = first; i < end; i++)
            {
                var region = m_Regions[i];
                if (region.Id == viewedId) return i;
                if (firstAvailable < 0 && region.Available) firstAvailable = i;
            }

            // The remembered entry disappeared. Prefer a runnable entry in this group.
            return firstAvailable >= 0 ? firstAvailable : first;
        }

        void StartRegion()
        {
            if (m_RegionIndex < 0) return;
            var r = m_Regions[m_RegionIndex];
            if (!r.Available || r.Start == null) return;
            PlayerPrefs.SetString(PrefRegion, r.Id);
            PlayerPrefs.Save();
            Debug.Log(Options.StartLine("region " + r.Id));
            r.Start();
        }

        void RefreshRegion()
        {
            if (m_RegionIndex < 0 || m_RegionLabel == null) return;
            var r = m_Regions[m_RegionIndex];
            int first = m_RegionGroupStarts[m_RegionGroupIndex];
            if (m_RegionGroup != null)
                m_RegionGroup.text = string.IsNullOrEmpty(r.Group) ? "Białystok i okolice" : r.Group;
            m_RegionLabel.text = r.Label;
            m_RegionLabel.color = r.Available ? k_Text : k_Muted;
            m_RegionDetail.text = (m_RegionIndex - first + 1) + "/" + (RegionGroupEnd - first) + " · " + r.Detail;
            m_RegionStart.interactable = r.Available;
            m_RegionStartText.text = r.Available ? RegionStartLabel : r.NoStart ? RegionTransitLabel : RegionMissingLabel;
            m_RegionStartText.color = r.Available ? k_Text : k_Muted;
        }

        float BuildRegionPicker(IReadOnlyList<BootRegionChoice> regions, float left, float y)
        {
            m_Regions = regions;
            m_RegionIndex = InitialRegionIndex(regions, PlayerPrefs.GetString(PrefRegion, ""));
            if (m_RegionIndex < 0) return y;   // no region of the catalog in this APK: no picker
            m_RegionGroupStarts.Add(0);
            for (int i = 1; i < regions.Count; i++)
                if (regions[i].Group != regions[i - 1].Group) m_RegionGroupStarts.Add(i);
            m_RegionGroupIndex = m_RegionGroupStarts.FindLastIndex(first => first <= m_RegionIndex);

            const float arrowW = 96f, rowH = 88f;
            float bw = ColW - 2f * (arrowW + Gap);
            y -= 8f;
            if (m_RegionGroupStarts.Count > 1)
            {
                var previous = Button(m_Block, "<", new Vector2(left, y - 36f), new Vector2(arrowW, 36f), 26,
                    TextAnchor.MiddleCenter, () => StepRegionGroup(-1));
                previous.name = PreviousRegionGroupName;
                var nextGroup = Button(m_Block, ">", new Vector2(left + ColW - arrowW, y - 36f), new Vector2(arrowW, 36f), 26,
                    TextAnchor.MiddleCenter, () => StepRegionGroup(1));
                nextGroup.name = NextRegionGroupName;
                m_Nav[0].Add(new[] { previous.GetComponent<Selectable>(), nextGroup.GetComponent<Selectable>() });
            }
            if (!string.IsNullOrEmpty(regions[0].Group) || m_RegionGroupStarts.Count > 1)
            {
                m_RegionGroup = Label(m_Block, "HeaderRegion", "", 24, TextAnchor.MiddleCenter, k_Text,
                    new Vector2(left + arrowW + Gap, y - 36f), new Vector2(bw, 36f));
                m_RegionGroup.font = UiFonts.Strong;
            }
            else
                Head("HeaderRegion", "WYBIERZ REGION", new Vector2(left, y - 36f));
            y -= 44f;
            var prev = Button(m_Block, "<", new Vector2(left, y - rowH), new Vector2(arrowW, rowH), 40, TextAnchor.MiddleCenter, () => StepRegion(-1));
            prev.name = RegionPrevName;
            var next = Button(m_Block, ">", new Vector2(left + ColW - arrowW, y - rowH), new Vector2(arrowW, rowH), 40, TextAnchor.MiddleCenter, () => StepRegion(1));
            next.name = RegionNextName;
            m_Nav[0].Add(new[] { prev.GetComponent<Selectable>(), next.GetComponent<Selectable>() });
            var box = Rect("RegionBox", m_Block);
            Place(box, new Vector2(left + arrowW + Gap, y - rowH), new Vector2(bw, rowH));
            var bg = box.gameObject.AddComponent<Image>();
            bg.color = k_Panel; bg.raycastTarget = false;
            m_RegionLabel = Label(box, "RegionLabel", "", 28, TextAnchor.MiddleLeft, k_Text, new Vector2(-bw * 0.5f + 16f, 0f), new Vector2(bw - 32f, rowH * 0.5f));
            m_RegionDetail = Label(box, "RegionDetail", "", 21, TextAnchor.MiddleLeft, k_Muted, new Vector2(-bw * 0.5f + 16f, -rowH * 0.5f + 4f), new Vector2(bw - 32f, rowH * 0.5f - 4f));
            foreach (var t in new[] { m_RegionLabel, m_RegionDetail })
            {
                // Long street names shrink instead of running under the arrows.
                t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = t.fontSize;
            }
            y -= rowH + Gap;
            var go = Button(m_Block, RegionStartLabel, new Vector2(left, y - BtnH), new Vector2(ColW, BtnH), 31, TextAnchor.MiddleLeft, StartRegion);
            go.name = RegionStartName;
            m_RegionStart = go.GetComponent<Button>();
            m_Nav[0].Add(new Selectable[] { m_RegionStart });
            m_RegionStartText = go.GetComponentInChildren<Text>();
            m_RegionStartText.rectTransform.offsetMin = new Vector2(32f, 0f);
            y -= BtnH + Gap;
            m_Refresh.Add(RefreshRegion);
            return y;
        }

        // ---- background (D87): a still from the game, darkened evenly, with a matte panel behind the menu block
        /// <summary>Resources path of the menu photo (file: <c>_Project/UI/Resources/UI/MenuBackground/menu_bg.png</c>, supplied
        /// by the lead from a game capture; no brands). Missing file = plain dark background.</summary>
        public const string BackgroundResource = "UI/MenuBackground/menu_bg";
        public const string BackdropName = "MenuBackdrop", BackdropPhotoName = "Photo", BackdropPanelName = "BlockPanel";
        /// <summary>Panel margin around the menu items (canvas units).</summary>
        public const float PanelPad = 48f;

        Texture2D m_BackgroundTex;
        RectTransform m_BackdropSafe, m_BackdropPanel;

        /// <summary>True when the menu photo was found and is shown (tests, captures).</summary>
        public bool HasBackgroundPhoto => m_BackgroundTex != null;

        /// <summary>
        /// Full-screen layer under the safe area (first sibling of the canvas root, never part of the menu block, so the
        /// safe-area / overlay checks of the menu items stay as they were). Photo: cover the screen without stretching
        /// (AspectRatioFitter, envelope), even scrim. Panel: tracks the block (safe-area anchors + diagnostics shift).
        /// </summary>
        void BuildBackdrop(Transform canvasRoot)
        {
            var root = Rect(BackdropName, canvasRoot);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            root.SetAsFirstSibling();

            m_BackgroundTex = Resources.Load<Texture2D>(BackgroundResource);
            var baseImg = root.gameObject.AddComponent<Image>();
            baseImg.color = m_BackgroundTex != null ? Color.black : Game.Controls.UiPalette.MenuFallback;
            baseImg.raycastTarget = false;
            if (m_BackgroundTex != null)
            {
                var photo = Rect(BackdropPhotoName, root);
                photo.anchorMin = Vector2.zero; photo.anchorMax = Vector2.one; photo.offsetMin = photo.offsetMax = Vector2.zero;
                var raw = photo.gameObject.AddComponent<RawImage>();
                raw.texture = m_BackgroundTex; raw.raycastTarget = false;
                var fit = photo.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = m_BackgroundTex.width / (float)Mathf.Max(1, m_BackgroundTex.height);
                var scrim = Rect("Scrim", root);
                scrim.anchorMin = Vector2.zero; scrim.anchorMax = Vector2.one; scrim.offsetMin = scrim.offsetMax = Vector2.zero;
                var si = scrim.gameObject.AddComponent<Image>(); si.color = Game.Controls.UiPalette.MenuPhotoScrim; si.raycastTarget = false;
            }
            else Debug.Log("[UI] menu background " + BackgroundResource + " missing - plain dark background");

            m_BackdropSafe = Rect("SafeMirror", root);
            m_BackdropPanel = Rect(BackdropPanelName, m_BackdropSafe);
            var pi = m_BackdropPanel.gameObject.AddComponent<Image>(); pi.color = Game.Controls.UiPalette.MenuPanel; pi.raycastTarget = false;
            m_BackdropPanel.gameObject.SetActive(false);   // placed once the block is measured
        }

        /// <summary>Keeps the panel behind the block: same anchors as the safe area, same shift as the block.</summary>
        void SyncBackdropPanel()
        {
            if (m_BackdropSafe == null || m_Safe == null || m_Block == null) return;
            m_BackdropSafe.anchorMin = m_Safe.anchorMin; m_BackdropSafe.anchorMax = m_Safe.anchorMax;
            m_BackdropSafe.offsetMin = m_Safe.offsetMin; m_BackdropSafe.offsetMax = m_Safe.offsetMax;
            if (m_BlockBounds.width <= 0f) return;
            Place(m_BackdropPanel, m_BlockBounds.min - new Vector2(PanelPad, PanelPad) + m_Block.anchoredPosition,
                m_BlockBounds.size + new Vector2(2f * PanelPad, 2f * PanelPad));
            m_BackdropPanel.gameObject.SetActive(true);
        }

        void Build(Camera cam, IReadOnlyList<(string label, Action action)> starts, Action openSettings, Action openAbout,
                   IReadOnlyList<BootRegionChoice> regions)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = cam != null ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam != null ? Mathf.Max(cam.nearClipPlane * 2f, 0.5f) : 1f;
            canvas.sortingOrder = 1100;
            gameObject.AddComponent<GraphicRaycaster>();
            m_Font = UiFonts.Default;

            m_View = new UiViewport(canvas);
            m_Safe = m_View.SafeArea;
            m_View.Refresh();
            m_Block = Rect("Block", m_Safe);
            m_Block.anchorMin = Vector2.zero; m_Block.anchorMax = Vector2.one;
            m_Block.offsetMin = m_Block.offsetMax = Vector2.zero;
            BuildBackdrop(canvas.transform);

            // Centred block: left column starts, gap 80, right column options.
            float total = 2 * ColW + 80f, left = -total * 0.5f, right = left + ColW + 80f;
            float top = 400f;   // block top (centre-anchored, y up)

            var titleText = Label(m_Block, "Title", "KAMION — JAZDA TESTOWA", 34, TextAnchor.LowerLeft, k_Text, new Vector2(left, top + 52f), new Vector2(total, 44f));
            titleText.font = UiFonts.Strong;
            // ADR 0277 notice (hidden until ShowNotice): one line between the title (top + 52) and the column headers (top + 28),
            // shrinks to fit the block width instead of running into them. Child of m_Block (int-h3-s23), so it moves with the
            // block when the diagnostics overlay shifts the menu (ADR 0276) and stays inside MeasureBlock's frame.
            m_Notice = Label(m_Block, NoticeName, "", 20, TextAnchor.MiddleLeft, k_Amber, new Vector2(left, top + 26f), new Vector2(total, 26f));
            m_Notice.horizontalOverflow = HorizontalWrapMode.Wrap; m_Notice.verticalOverflow = VerticalWrapMode.Truncate;
            m_Notice.resizeTextForBestFit = true; m_Notice.resizeTextMinSize = 14; m_Notice.resizeTextMaxSize = 20;
            m_Notice.gameObject.SetActive(false);

            // ---- left: starts
            Head("HeaderStart", "MIEJSCE STARTU", new Vector2(left, top - 8f));
            float y = top - 52f;
            for (int i = 0; i < starts.Count; i++)
            {
                var s = starts[i];
                string label = s.label;
                var action = s.action;
                var b = Button(m_Block, label, new Vector2(left, y - BtnH), new Vector2(ColW, BtnH), 31, TextAnchor.MiddleLeft, () =>
                {
                    Debug.Log(Options.StartLine(label));
                    action();
                });
                b.GetComponentInChildren<Text>().rectTransform.offsetMin = new Vector2(32f, 0f);
                m_Nav[0].Add(new[] { b.GetComponent<Selectable>() });
                if (m_FirstItem == null) m_FirstItem = b;
                y -= BtnH + Gap;
            }
            if (regions != null && regions.Count > 0) y = BuildRegionPicker(regions, left, y);

            // ---- right: options
            Head("HeaderOptions", "OPCJE", new Vector2(right, top - 8f));
            float oy = top - 52f;
            Segments("Oświetlenie trasy", StartMenuOptions.LightingLabels, right, ref oy,
                () => Options.Lighting, i => Options.SetLighting(i));
            Segments("Jakość grafiki", Array.ConvertAll(QualityTiers.Names, Settings.PcSettingsTexts.GraphicsTierLabel), right, ref oy,
                () => Array.IndexOf(QualityTiers.Names, Options.Tier), i => Options.SetTier(QualityTiers.Names[i]));
            string[] fpsNames = new string[QualityTiers.SupportedFrameRates.Length];
            for (int i = 0; i < fpsNames.Length; i++) fpsNames[i] = QualityTiers.SupportedFrameRates[i] + " FPS";
            Segments("Limit klatek", fpsNames, right, ref oy,
                () => Array.IndexOf(QualityTiers.SupportedFrameRates, Options.Fps),
                i => Options.SetFps(QualityTiers.SupportedFrameRates[i]));
            oy -= 8f;
            // Settings and "Informacje" (attributions + licences, LICENSES-AUDIT-S20 R-P0-1) share one row. ADR 0283: on a PC one
            // "Ustawienia" button opens the tabbed screen (Grafika / Sterowanie / Dźwięk / Rozgrywka / Lusterka); its
            // "Sterowanie" tab leads to the wheel / pedal / camera panel. Phones keep the control settings button.
            const float aboutW = 250f;
            bool tabbed = m_OpenPcSettings != null;
            UnityEngine.Events.UnityAction openSettingsAction = tabbed
                ? (UnityEngine.Events.UnityAction)(() => { Game.UI.Settings.PcSettingsPanel.OpenControlSettings = openSettings; m_OpenPcSettings?.Invoke(); })
                : () => openSettings?.Invoke();
            var settingsBtn = Button(m_Block, tabbed ? Game.UI.Settings.PcSettingsTexts.MenuButton : "Ustawienia sterowania", new Vector2(right, oy - 80f),
                new Vector2(ColW - aboutW - Gap, 80f), 32, TextAnchor.MiddleCenter, openSettingsAction);
            if (tabbed) settingsBtn.name = PcSettingsName;
            var aboutBtn = Button(m_Block, AboutLabel, new Vector2(right + ColW - aboutW, oy - 80f), new Vector2(aboutW, 80f), 32, TextAnchor.MiddleCenter, () => openAbout?.Invoke());
            m_Nav[1].Add(new[] { settingsBtn.GetComponent<Selectable>(), aboutBtn.GetComponent<Selectable>() });
            m_Footer = Label(m_Block, "Footer", "", 22, TextAnchor.UpperLeft, k_Muted, new Vector2(right, oy - 80f - 12f - 70f), new Vector2(ColW, 70f));
            m_Footer.horizontalOverflow = HorizontalWrapMode.Wrap;
            RefreshFooter();

            m_BlockBounds = MeasureBlock(m_Block);
            PublishBlock();
            ApplyOverlayLayout();
            SyncBackdropPanel();

            UiFocus.EnsureEventSystem();
            UiFocus.ApplyGrid(m_Nav);
            if (m_FirstItem == null && m_RegionStart != null) m_FirstItem = m_RegionStart.gameObject;
            UiFocus.Push(this, m_FirstItem, m_View.Desktop);   // monitor: Enter / pad A starts at once; touch: no frame until a pad moves
            foreach (var r in m_Refresh) r();
        }

        void OnDestroy()
        {
            UiFocus.Pop(this, false);
            MenuOverlayBoard.MenuActive = false;
            if (m_BackgroundTex != null) { Resources.UnloadAsset(m_BackgroundTex); m_BackgroundTex = null; }   // not kept while driving
        }

        /// <summary>Bounding box of the direct children (all centre-anchored with a bottom-left pivot, see <see cref="Place"/>).</summary>
        static Rect MeasureBlock(RectTransform block)
        {
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            for (int i = 0; i < block.childCount; i++)
            {
                var c = (RectTransform)block.GetChild(i);
                Vector2 p = c.anchoredPosition, s = c.sizeDelta;
                xMin = Mathf.Min(xMin, p.x); yMin = Mathf.Min(yMin, p.y);
                xMax = Mathf.Max(xMax, p.x + s.x); yMax = Mathf.Max(yMax, p.y + s.y);
            }
            return xMin > xMax ? default(UnityEngine.Rect) : UnityEngine.Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        Text m_Footer;
        bool? m_FooterDesktop;

        /// <summary>Footer hint (int-ui-s23 §7 p.2): a monitor names the key, a phone the on-screen button. Pure (tests).</summary>
        public static string FooterHint(bool desktop) => desktop
            ? "Menu podczas jazdy: Esc lub środkowy prawy przycisk pada."
            : "W trakcie jazdy wrócisz tu przez przycisk Menu.";

        /// <summary>Footer text shown now (tests).</summary>
        public string FooterText => m_Footer != null ? m_Footer.text : "";

        /// <summary>The form factor is known only after the viewport settles (the launch argument <c>ui_touch</c> and the
        /// D85 migration can change it after Build): the footer follows every change instead of the value at Build.</summary>
        void RefreshFooter()
        {
            if (m_Footer == null || m_View == null) return;
            bool d = m_View.Desktop;
            if (m_FooterDesktop == d) return;
            m_FooterDesktop = d;
            m_Footer.text = FooterHint(d) + "\nWersja: " + BuildInfo.Current.IdentityLabel;
        }

        /// <summary>Name of the notice line (tests).</summary>
        public const string NoticeName = "Notice";
        Text m_Notice;

        /// <summary>Notice text shown under the title ("" = none; tests).</summary>
        public string NoticeText => m_Notice != null ? m_Notice.text : "";

        /// <summary>
        /// One amber line under the title, e.g. why the last start failed (ADR 0277). Plain text, no dialog: the menu stays
        /// usable and the notice disappears with the next start. Empty / null hides it.
        /// </summary>
        public void ShowNotice(string text)
        {
            if (m_Notice == null) return;
            m_Notice.text = text ?? "";
            m_Notice.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        /// <summary>Re-reads tier / fps / lighting (the options can also change from outside, e.g. a launch argument).</summary>
        public void RefreshNow() { foreach (var r in m_Refresh) r(); }

        void Segments(string title, string[] names, float x, ref float y, Func<int> current, Action<int> set)
        {
            Label(m_Block, "Label " + title, title, 26, TextAnchor.LowerLeft, k_Muted, new Vector2(x, y - 34f), new Vector2(ColW, 34f));
            y -= 40f;
            float gap = 8f, w = (ColW - gap * (names.Length - 1)) / names.Length, h = 66f;
            var images = new Image[names.Length];
            var labels = new Text[names.Length];
            var row = new Selectable[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                var b = Button(m_Block, names[i], new Vector2(x + i * (w + gap), y - h), new Vector2(w, h), 28, TextAnchor.MiddleCenter, () => { set(idx); RefreshNow(); });
                images[i] = b.GetComponent<Image>();
                labels[i] = b.GetComponentInChildren<Text>();
                row[i] = b.GetComponent<Selectable>();
            }
            m_Nav[1].Add(row);
            m_Refresh.Add(() =>
            {
                int c = current();
                for (int i = 0; i < images.Length; i++)
                {
                    bool on = i == c;   // ADR 0283: chosen segment inverted (light fill, dark SemiBold text)
                    images[i].color = on ? k_ButtonOn : k_Button;
                    labels[i].color = on ? k_TextOn : k_Text;
                    labels[i].font = on ? UiFonts.Strong : m_Font;
                }
            });
            y -= h + 22f;
        }

        /// <summary>Section head (ADR 0283): SemiBold warm white with a short amber mark - not a pale caption (D84).</summary>
        void Head(string name, string text, Vector2 bottomLeft)
        {
            var mark = Rect(name + "Mark", m_Block);
            Place(mark, bottomLeft + new Vector2(0f, 6f), new Vector2(6f, 24f));
            var mi = mark.gameObject.AddComponent<Image>(); mi.color = k_Amber; mi.raycastTarget = false;
            var l = Label(m_Block, name, text, 24, TextAnchor.LowerLeft, k_Text, bottomLeft + new Vector2(18f, 0f), new Vector2(ColW - 18f, 36f));
            l.font = UiFonts.Strong;
        }

        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        // Centre-anchored, bottom-left pivot: positions are offsets from the screen centre of the safe area.
        static void Place(RectTransform rt, Vector2 bottomLeft, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = Vector2.zero; rt.anchoredPosition = bottomLeft; rt.sizeDelta = size;
        }

        Text Label(Transform parent, string name, string text, int size, TextAnchor align, Color color, Vector2 bottomLeft, Vector2 box)
        {
            var rt = Rect(name, parent);
            Place(rt, bottomLeft, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = m_Font; t.fontSize = size; t.color = color; t.alignment = align; t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        GameObject Button(Transform parent, string text, Vector2 bottomLeft, Vector2 size, int fontSize, TextAnchor align, UnityEngine.Events.UnityAction onClick)
        {
            var rt = Rect(text, parent);
            Place(rt, bottomLeft, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = k_Button;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(onClick);
            UiFocus.Decorate(b);
            var t = Label(rt, "Label", text, fontSize, align, k_Text, Vector2.zero, size);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
            return rt.gameObject;
        }
    }

    /// <summary>One region of the start menu. <see cref="Available"/> indicates that the player can start there.</summary>
    public readonly struct BootRegionChoice
    {
        public readonly string Id, Label, Detail, Group;
        public readonly bool Available, NoStart;
        public readonly Action Start;

        public BootRegionChoice(string id, string label, string detail, bool available, Action start,
                                string group = null, bool noStart = false)
        {
            Id = id ?? ""; Label = label ?? Id; Detail = detail ?? ""; Available = available && !noStart; Start = start;
            Group = group ?? ""; NoStart = noStart;
        }
    }
}
