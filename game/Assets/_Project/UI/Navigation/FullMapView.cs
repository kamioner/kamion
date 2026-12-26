using System;
using System.Collections.Generic;
using Game.Controls;
using Game.Core.Navigation;
using Game.UI.CabDisplays;
using Game.UI.Layout;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using P = Game.UI.CabDisplays.DisplayPalette;

namespace Game.UI.Navigation
{
    /// <summary>
    /// Full-screen map for choosing the destination (ADR 0150). North-up vector map of the region from our own data
    /// (OSM-derived roads with street names along them, BDOT10k/OSM buildings), the truck, the destination pin, the
    /// planned route. Drag = pan, pinch / wheel = zoom, tap = destination pin; "Wyznacz trasę" plans with the GPS planner,
    /// "Wyczyść trasę" removes it. The simulation is PAUSED while the map is open (Time.timeScale 0 + audio pause): the map
    /// covers the road, and truck navigations accept destination entry only at standstill. Android back closes it.
    /// </summary>
    public sealed class FullMapView : MonoBehaviour
    {
        const float Margin = 24f, BtnH = 88f, PanelH = 176f;
        static readonly Color k_Panel = new Color(0.07f, 0.075f, 0.08f, 0.96f);
        static readonly Color k_Button = new Color(0.17f, 0.18f, 0.19f, 1f);
        static readonly Color k_Primary = new Color(0.16f, 0.36f, 0.62f, 1f);   // route blue family (DisplayPalette.Nav.Route)
        static readonly Color k_Text = new Color(0.95f, 0.95f, 0.92f, 1f);
        static readonly Color k_Muted = new Color(0.68f, 0.69f, 0.68f, 1f);

        static FullMapView s_Open;
        public static bool IsOpen => s_Open != null && s_Open.m_Visible;

        /// <summary>Android back / Escape while the map is open: closes it and reports the key as consumed.</summary>
        public static bool HandleBack()
        {
            if (!IsOpen) return false;
            s_Open.Close();
            return true;
        }

        NavigationService m_Nav;
        Canvas m_UiCanvas;
        UiViewport m_View;
        RectTransform m_Root, m_SafeRt;
        RawImage m_Image;
        DisplayCanvas m_Canvas;
        Vector2 m_DesignSize;
        float m_Ppu;
        Vector2 m_Centre;
        float m_Zoom = 1f;
        bool m_Visible, m_Dirty = true;
        float m_RedrawT;
        float m_PrevTimeScale = 1f;
        bool m_Paused;
        int m_StateKey = int.MinValue;
        RoutePath m_DisplayedPath;
        Text m_TimedHgv;
        string[] m_DisplayedTripIds;
        Mesh m_Under;
        bool m_UnderNight;
        int m_UnderVer = -1;

        GameObject m_Panel;
        Text m_Title, m_Sub, m_PauseNote;
        Button m_Primary, m_Secondary;
        Button m_Trip;                 // ADR 0302: destination of the multi-tile trip
        Text m_TripLabel;
        Text m_OfferStatus;
        Text m_PrimaryLabel, m_SecondaryLabel;
        Action m_PrimaryAction, m_SecondaryAction;
        bool m_ShowTripProgress, m_TripArrived, m_ShowDock;
        string m_TripDistance = "", m_TripDetail;
        int m_TripMinutes;

        readonly TextBuffer m_B = new TextBuffer(48);
        int[] m_RoadOrder;
        NavMapData m_LabelMap;
        Vector4[] m_Placed = new Vector4[128];
        int m_PlacedCount;
        Vector2[] m_NameAt;
        byte[] m_NameN;

        // WORKING_VALUE: map units, bounded even for long itineraries.
        const int VisitHeight = 54;
        readonly Text[] m_Rows = new Text[5];
        readonly List<string> m_Visits = new List<string>();
        VisitButton m_VisitButton;
        Text m_VisitTitle;
        Button m_Back;
        NavTripsData m_OrdinaryTrips;
        Skins.DispatchBoard m_Board;
        readonly Skins.DispatchModel m_Dispatch = new Skins.DispatchModel();

        public Func<string, (string client, decimal? paymentPln)> OfferTerms { get; set; } = CareerCatalog.Terms;

        bool SyncDispatch() => m_Dispatch.Sync(m_Nav.TripIds, m_Nav.TripLabels, m_Nav.Trip?.Id,
            m_Nav.CargoOfferStatus ?? m_Nav.Trip?.Label ?? NavText.TripNone, m_Nav.RequestTrip);

        public void ShowOffers() => m_Board?.ShowOffers();

        string m_ProposedOffer;

        /// <summary>Opens the offers with <paramref name="id"/> selected as soon as the scan finds it (first course).
        /// Accepting it closes the map, so the player is back at the wheel.</summary>
        public void OpenOffer(string id, bool firstCourse = false)
        {
            Open();
            if (!m_Visible) return;
            OpenBase();
            m_Board?.ShowOffers(firstCourse ? id : null);
            m_ProposedOffer = id;
            m_CloseWhenAccepted = true;
        }
        bool m_CloseWhenAccepted;

        public void OpenBase()
        {
            if (!m_Visible || m_Board != null) return;
            SyncDispatch();
            m_Dispatch.Select(null);
            DrawMap(Skins.SkinCatalog.Current);
            m_Board = new Skins.DispatchBoard(m_Dispatch, ReturnToMap, m_Canvas?.Texture, m_Nav, OfferTerms,
                m_Nav.AbandonCargo, () => m_Nav.ActiveCargoId);
            GetComponent<GraphicRaycaster>().enabled = false;
            m_UiCanvas.enabled = false;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void ReturnToMap()
        {
            m_ProposedOffer = null;
            m_CloseWhenAccepted = false;
            m_Board?.Dispose();
            m_Board = null;
            GetComponent<GraphicRaycaster>().enabled = true;
            m_UiCanvas.enabled = m_Visible;
            m_StateKey = int.MinValue;
            m_Dirty = true;
        }
        GameObject m_Previous, m_First;
        NavTrip m_SourceTrip;
        int m_SourceLeg = -1, m_CurrentVisit = -1, m_FirstVisit, m_Capacity;

        public bool VisitsCollapsed { get; private set; }

        public void SetVisitsCollapsed(bool collapsed)
        {
            VisitsCollapsed = collapsed;
            PaintVisits();
        }

        // Accept an ordered snapshot and a zero-based visit index. No cursor ownership in UI.
        public void SetVisits(IEnumerable<string> segments, int visitIndex, Func<string, string> nameOf = null)
        {
            m_SourceTrip = m_Nav.Trip;
            m_SourceLeg = m_SourceTrip?.Current ?? -1;
            m_Visits.Clear();
            if (segments != null)
                foreach (string id in TownPassage.Visits(segments))
                {
                    string label = nameOf?.Invoke(id);
                    m_Visits.Add(string.IsNullOrWhiteSpace(label) ? id : label);
                }
            m_CurrentVisit = visitIndex >= 0 && visitIndex < m_Visits.Count ? visitIndex : -1;
            CentreVisits();
        }

        void SyncVisits()
        {
            var trip = m_Nav.Trip;
            int leg = trip?.Current ?? -1;
            if (trip == m_SourceTrip && leg == m_SourceLeg) return;
            // Until town boundaries are supplied, use the trip's region IDs in travel order.
            var ids = trip == null ? Array.Empty<string>() : Array.ConvertAll(trip.Legs, l => l.RegionId);
            int index = -1;
            if (leg >= 0 && !string.IsNullOrEmpty(ids[leg]))
                foreach (var _ in TownPassage.Visits(new ArraySegment<string>(ids, 0, leg + 1))) index++;
            SetVisits(ids, index, id => !string.IsNullOrEmpty(id) && char.IsUpper(id[0])
                ? Skins.PlaceNames.Safe(id, Skins.PlaceNames.Unknown) : Skins.PlaceCatalog.Current.Place(id));
        }

        void CentreVisits()
        {
            m_FirstVisit = Mathf.Clamp(m_CurrentVisit - m_Capacity / 2, 0, Mathf.Max(0, m_Visits.Count - m_Capacity));
            PaintVisits();
        }

        internal bool ScrollVisits(int step)
        {
            if (VisitsCollapsed || m_Capacity == 0) return false;
            int next = Mathf.Clamp(m_FirstVisit + step, 0, Mathf.Max(0, m_Visits.Count - m_Capacity));
            if (next == m_FirstVisit) return false;
            m_FirstVisit = next;
            PaintVisits();
            return true;
        }

        void BuildVisits()
        {
            var rt = NewRect("Visits", m_SafeRt);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.up;
            rt.anchoredPosition = new Vector2(Margin, -Margin - 276f);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = UiPalette.Panel;
            m_VisitButton = rt.gameObject.AddComponent<VisitButton>();
            m_VisitButton.owner = this;
            m_VisitButton.targetGraphic = bg;
            m_VisitButton.onClick.AddListener(() => SetVisitsCollapsed(!VisitsCollapsed));
            UiFocus.Decorate(m_VisitButton, Close);
            Text Line(string id, int n)
            {
                var t = Label(rt, id, "", 26, TextAnchor.MiddleLeft, UiPalette.Ink);
                t.supportRichText = false;
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 21;
                t.resizeTextMaxSize = 26;
                var r = t.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
                r.anchoredPosition = new Vector2(18, -n * VisitHeight);
                r.sizeDelta = new Vector2(444, VisitHeight);
                return t;
            }
            m_VisitTitle = Line("VisitProgress", 0);
            for (int i = 0; i < m_Rows.Length; i++) m_Rows[i] = Line("Visit" + i, i + 1);
            m_VisitButton.gameObject.SetActive(false);
        }

        void PaintVisits()
        {
            int count = m_Visits.Count;
            m_VisitButton.gameObject.SetActive(count > 0);
            int shown = VisitsCollapsed ? 0 : Mathf.Min(count, m_Capacity);
            ((RectTransform)m_VisitButton.transform).sizeDelta = new Vector2(480, VisitHeight * (shown + 1));
            string progress = m_CurrentVisit < 0 ? "–" : (m_CurrentVisit + 1).ToString();
            m_VisitTitle.text = $"Wizyty   {progress} / {count}       {(shown > 0 ? "Zwiń" : "Rozwiń")}";
            for (int i = 0; i < m_Rows.Length; i++)
            {
                var row = m_Rows[i];
                row.gameObject.SetActive(i < shown);
                if (i >= shown) continue;
                int index = m_FirstVisit + i;
                bool here = index == m_CurrentVisit;
                row.color = here ? UiPalette.Accent : UiPalette.Ink;
                row.text = $"{index + 1}.   {m_Visits[index]}" + (here ? "   • teraz" : "");
            }
        }

        GameObject FirstControl => m_VisitButton.gameObject.activeSelf ? m_VisitButton.gameObject : m_Back.gameObject;

        void ReleaseFocus()
        {
            var es = EventSystem.current;
            bool top = UiFocus.IsTop(this);
            UiFocus.Pop(this, false);
            if (!top || es == null) return;
            es.firstSelectedGameObject = m_First;
            es.SetSelectedGameObject(m_Previous != null && m_Previous.activeInHierarchy ? m_Previous : null);
            m_Previous = m_First = null;
        }

        public DisplayCanvas MapCanvas => m_Canvas;
        public Vector2 Centre => m_Centre;
        public float Zoom => m_Zoom;

        /// <param name="cam">null = Screen Space - Overlay (runtime); a camera for captures (Camera.Render).</param>
        public static FullMapView Create(NavigationService nav, Camera cam = null)
        {
            var go = new GameObject("NavFullMap") { layer = 5 };
            var v = go.AddComponent<FullMapView>();
            v.m_Nav = nav;
            v.Build(cam);
            v.SetVisible(false);
            return v;
        }

        public void OverrideScreen(Vector2 px, Rect safePx, float dpi)
        {
            m_View.OverrideScreen(px, safePx, dpi); m_View.Refresh(); EnsureCanvas();
            m_Zoom = DefaultZoom(); Recenter(); Relayout();
        }

        void Build(Camera cam)
        {
            m_UiCanvas = gameObject.AddComponent<Canvas>();
            m_UiCanvas.renderMode = cam != null ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
            m_UiCanvas.worldCamera = cam;
            m_UiCanvas.planeDistance = cam != null ? Mathf.Max(cam.nearClipPlane * 2f, 0.11f) : 1f;
            m_UiCanvas.sortingOrder = 950;   // above the driving HUD (900)
            gameObject.AddComponent<GraphicRaycaster>();
            m_View = new UiViewport(m_UiCanvas);
            m_Root = (RectTransform)transform;
            m_SafeRt = m_View.SafeArea;

            var img = NewRect("Map", m_Root);
            img.SetAsFirstSibling();
            Stretch(img);
            m_Image = img.gameObject.AddComponent<RawImage>();
            m_Image.color = Color.white;
            var gest = img.gameObject.AddComponent<MapGestures>();
            gest.owner = this;

            // Top left: back. Top right: zoom + recentre. Bottom: destination panel.
            BuildVisits();
            m_Back = Btn(m_SafeRt, "Back", new Vector2(0f, 1f), new Vector2(Margin, -Margin - 80f), new Vector2(190f, 80f), NavText.Back, 28, k_Button, Close, out _);
            Btn(m_SafeRt, "Base", new Vector2(0f, 1f), new Vector2(Margin + 196f, -Margin - 80f),
                new Vector2(184f, 80f), "Baza", 26, k_Button, OpenBase, out _);
            Btn(m_SafeRt, "ZoomIn", new Vector2(1f, 1f), new Vector2(-Margin - 88f, -Margin - 88f), new Vector2(88f, 88f), NavText.ZoomIn, 40, k_Button, () => ZoomBy(1.6f), out _);
            Btn(m_SafeRt, "ZoomOut", new Vector2(1f, 1f), new Vector2(-Margin - 88f, -Margin - 184f), new Vector2(88f, 88f), NavText.ZoomOut, 40, k_Button, () => ZoomBy(1f / 1.6f), out _);
            Btn(m_SafeRt, "Recenter", new Vector2(1f, 1f), new Vector2(-Margin - 132f, -Margin - 280f), new Vector2(132f, 80f), NavText.Recenter, 24, k_Button, Recenter, out _);
            m_Trip = Btn(m_SafeRt, "Trip", new Vector2(0f, 1f), new Vector2(Margin, -Margin - 176f), new Vector2(380f, 80f), "", 24, k_Button, CycleTrip, out m_TripLabel);
            var offers = NewRect("CargoOffers", m_SafeRt);
            offers.anchorMin = offers.anchorMax = offers.pivot = new Vector2(0f, 1f);
            offers.anchoredPosition = new Vector2(Margin, -Margin - 184f);
            offers.sizeDelta = new Vector2(380f, 80f);
            var background = offers.gameObject.AddComponent<Image>();
            background.color = k_Panel;
            background.raycastTarget = false;
            m_OfferStatus = Label(offers, "OfferStatus", "", 22, TextAnchor.MiddleCenter, k_Text);
            Stretch(m_OfferStatus.rectTransform);
            var pn = NewRect("PauseNote", m_SafeRt);
            pn.anchorMin = pn.anchorMax = new Vector2(0.5f, 1f); pn.pivot = new Vector2(0.5f, 1f);
            pn.anchoredPosition = new Vector2(0f, -Margin); pn.sizeDelta = new Vector2(560f, 48f);
            var pni = pn.gameObject.AddComponent<Image>(); pni.color = k_Panel; pni.raycastTarget = false;
            m_PauseNote = Label(pn, "Text", NavText.Paused, 21, TextAnchor.MiddleCenter, k_Muted);
            Stretch((RectTransform)m_PauseNote.transform);

            var panel = NewRect("Panel", m_SafeRt);
            m_Panel = panel.gameObject;
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f); panel.pivot = new Vector2(0.5f, 0f);
            var pimg = panel.gameObject.AddComponent<Image>(); pimg.color = k_Panel;
            m_Title = Label(panel, "Title", "", 30, TextAnchor.UpperLeft, k_Text);
            m_Sub = Label(panel, "Sub", "", 23, TextAnchor.UpperLeft, k_Muted);
            m_TimedHgv = Label(panel, "TimedHgv", "", 23, TextAnchor.MiddleLeft, k_Text);
            m_Primary = Btn(panel, "Primary", new Vector2(1f, 0f), Vector2.zero, new Vector2(280f, BtnH), "", 28, k_Primary, () => m_PrimaryAction?.Invoke(), out m_PrimaryLabel);
            m_Secondary = Btn(panel, "Secondary", new Vector2(1f, 0f), Vector2.zero, new Vector2(240f, BtnH), "", 26, k_Button, () => m_SecondaryAction?.Invoke(), out m_SecondaryLabel);
            EnsureEventSystem();
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        // ------------------------------------------------------------------ open / close

        public void Open()
        {
            if (m_Visible || m_Nav == null || !m_Nav.Ready) return;
            if (m_Nav.WithoutGps) m_Nav.EnableGps?.Invoke();
            m_Previous = EventSystem.current?.currentSelectedGameObject;
            m_First = EventSystem.current?.firstSelectedGameObject;
            s_Open = this;
            SetVisible(true);
            m_Nav.RefreshTripChoices?.Invoke();
            if (!m_Paused)
            {
                m_PrevTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                AudioListener.pause = true;
                m_Paused = true;
            }
            m_View.Invalidate();
            m_View.Refresh();
            EnsureCanvas();
            Recenter();
            m_Zoom = DefaultZoom();
            m_StateKey = int.MinValue;
            Relayout();
            UiFocus.Push(this, FirstControl, true);
            Debug.Log("[NAV] map open (simulation paused)");
        }

        public void Close()
        {
            m_ProposedOffer = null;
            m_CloseWhenAccepted = false;
            if (m_Board != null) ReturnToMap();
            if (m_Visible) ReleaseFocus();
            SetVisible(false);
            m_Nav?.StopTripChoiceRefresh?.Invoke();
            if (m_Paused)
            {
                Time.timeScale = m_PrevTimeScale > 0f ? m_PrevTimeScale : 1f;
                AudioListener.pause = false;
                m_Paused = false;
            }
            m_Canvas?.Dispose(); m_Canvas = null;   // a full-screen render texture is not kept while driving
            m_Image.texture = null;
            if (s_Open == this) s_Open = null;
        }

        void OnEnable() => Font.textureRebuilt += OnFontRebuilt;
        void OnDisable()
        {
            Font.textureRebuilt -= OnFontRebuilt;
            if (m_Visible) Close();
        }

        void OnFontRebuilt(Font f)
        {
            if (m_Canvas == null || f != m_Canvas.Font) return;
            foreach (float s in s_Sizes) m_Canvas.RequestGlyphs(NavText.Charset, s);
            m_Dirty = true;
        }

        void OnDestroy()
        {
            if (m_Visible) m_Nav?.StopTripChoiceRefresh?.Invoke();
            if (m_Paused) { Time.timeScale = m_PrevTimeScale > 0f ? m_PrevTimeScale : 1f; AudioListener.pause = false; m_Paused = false; }
            m_Canvas?.Dispose(); m_Canvas = null;
            if (s_Open == this) s_Open = null;
        }

        void SetVisible(bool on)
        {
            m_Visible = on;
            if (m_UiCanvas != null) m_UiCanvas.enabled = on;
            var gr = GetComponent<GraphicRaycaster>();
            if (gr != null) gr.enabled = on;
        }

        float DefaultZoom() => Mathf.Min(m_DesignSize.x, m_DesignSize.y) / 900f;   // ~900 m across the short side. WORKING_VALUE.
        float MinZoom => Mathf.Min(m_DesignSize.x, m_DesignSize.y) / 3200f;
        float MaxZoom => Mathf.Min(m_DesignSize.x, m_DesignSize.y) / 110f;

        void EnsureCanvas()
        {
            Vector2 px = m_View.PixelSize;   // the viewport's pixel size (honours the capture / test override)
            float ppu = m_View.PixelsPerUnit;
            if (px.x < 1f || px.y < 1f) px = new Vector2(Screen.width, Screen.height);
            Vector2 units = new Vector2(Mathf.Round(px.x / ppu), Mathf.Round(px.y / ppu));
            if (m_Canvas != null && units == m_DesignSize && Mathf.Approximately(ppu, m_Ppu)) return;
            m_Canvas?.Dispose();
            m_DesignSize = units; m_Ppu = ppu;
            // Render scale: full resolution, 0.75 on Low (a paused, static picture - fill cost is paid once per redraw).
            float scale = ppu * (QualitySettings.GetQualityLevel() <= 0 ? 0.75f : 1f);
            m_Canvas = new DisplayCanvas("FullMap", (int)units.x, (int)units.y, scale, 14000, UiFonts.Default, 1.0f);
            m_Image.texture = m_Canvas.Texture;
            m_Under = null;
            foreach (float s in s_Sizes) m_Canvas.RequestGlyphs(NavText.Charset, s);
            m_Dirty = true;
        }

        static readonly float[] s_Sizes = { 22f, 19f, 17f, 16f, 15f };

        // ------------------------------------------------------------------ view

        public void Recenter() { if (m_Nav != null && m_Nav.HasPosition) m_Centre = m_Nav.Position; m_Dirty = true; }

        public void ZoomBy(float k) => ZoomAbout(m_DesignSize * 0.5f, k);

        /// <summary>Zoom by <paramref name="k"/> keeping the map point under <paramref name="design"/> (design px, y down) fixed.</summary>
        public void ZoomAbout(Vector2 design, float k)
        {
            var xf = Xf();
            Vector2 w = xf.ToWorld(design);
            m_Zoom = Mathf.Clamp(m_Zoom * k, MinZoom, MaxZoom);
            xf = Xf();
            Vector2 w2 = xf.ToWorld(design);
            m_Centre += w - w2;
            ClampCentre();
            m_Dirty = true;
        }

        /// <summary>Pan by a design-px delta (y down).</summary>
        public void Pan(Vector2 designDelta)
        {
            m_Centre += new Vector2(-designDelta.x, designDelta.y) / m_Zoom;
            ClampCentre();
            m_Dirty = true;
        }

        void ClampCentre()
        {
            var g = m_Nav.Graph;
            if (g == null) return;
            m_Centre = new Vector2(Mathf.Clamp(m_Centre.x, g.Min.x, g.Max.x), Mathf.Clamp(m_Centre.y, g.Min.y, g.Max.y));
        }

        MapXf Xf() => MapXf.Make(m_Centre, 0f, m_Zoom, m_DesignSize.x * 0.5f, m_DesignSize.y * 0.5f);

        /// <summary>Tap at design px: sets the destination pin on the nearest road.</summary>
        public void TapAt(Vector2 design)
        {
            Vector2 w = Xf().ToWorld(design);
            m_Nav.SetPin(w);   // failure shows the "too far from a road" message
            m_StateKey = int.MinValue;
            m_Dirty = true;
        }

        public void PlanRoute()
        {
            m_Nav.PlanToPin();
            m_StateKey = int.MinValue;
            m_Dirty = true;
        }

        /// <summary>ADR 0302: next destination of the multi-tile trip (the corridor trips, then none).</summary>
        public void CycleTrip()
        {
            var ids = m_Nav.TripIds;
            if (ids == null || ids.Length == 0 || m_Nav.RequestTrip == null) return;
            int cur = m_Nav.Trip != null ? System.Array.IndexOf(ids, m_Nav.Trip.Id) : ids.Length;
            // Pickup offers expire on departure. Keep the current trip until explicitly cleared.
            if (cur < 0) return;
            // The GPS shortcut may only start catalogued ordinary routes.
            m_OrdinaryTrips ??= NavTripsData.LoadDefault();
            var next = Skins.DispatchModel.NextRoute(ids, cur, id => m_OrdinaryTrips.Find(id) != null);
            if (next == null && m_Nav.Trip == null) return;
            m_Nav.RequestTrip(next);
            m_StateKey = int.MinValue;
            m_Dirty = true;
        }

        public void ClearRoute()
        {
            m_Nav.ClearRoute();
            m_StateKey = int.MinValue;
            m_Dirty = true;
        }

        /// <summary>Screen pixel -> design px (y down) on the map image.</summary>
        public Vector2 ScreenToDesign(Vector2 screen, Camera eventCam)
        {
            var rt = (RectTransform)m_Image.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, eventCam, out Vector2 local);
            Rect r = rt.rect;
            return new Vector2((local.x - r.xMin) / Mathf.Max(1f, r.width) * m_DesignSize.x, (r.yMax - local.y) / Mathf.Max(1f, r.height) * m_DesignSize.y);
        }

        public float PixelsToDesign => m_UiCanvas.scaleFactor > 0f ? 1f / m_UiCanvas.scaleFactor : 1f;

        // ------------------------------------------------------------------ frame

        void LateUpdate()
        {
            if (!m_Visible) return;
            // Accepting on the board ends the pre-trip preview before the route can be shown.
            if (m_Nav.WithoutGps) { Close(); return; }
            if (m_Board != null)
            {
                if (SyncDispatch())
                {
                    if (m_Dispatch.Accepted)
                    {
                        if (m_CloseWhenAccepted) Close();
                        else ReturnToMap();
                    }
                    else if (m_ProposedOffer != null && m_Board.Propose(m_ProposedOffer)) m_ProposedOffer = null;
                    else m_Board.Refresh();
                }
                m_Board?.KeepFocus();
                return;
            }
            int key = StateKey();
            SyncVisits();
            UiFocus.RestoreIfLost(this, FirstControl);
            bool resized = m_View.Refresh();
            if (resized) EnsureCanvas();
            if (resized || key != m_StateKey || m_DisplayedTripIds != m_Nav.TripIds || m_DisplayedPath != m_Nav.Path)
            {
                m_StateKey = key;
                Relayout();
            }
            else if (m_ShowTripProgress) RefreshTripProgress();
            m_RedrawT += Time.unscaledDeltaTime;
            if (m_Dirty || m_RedrawT > 0.5f) DrawNow();
        }

        int StateKey()
        {
            int k = m_Nav.HasPin ? 1 : 0;
            k |= m_Nav.Trip != null ? 1 << 30 : 0;
            k |= m_Nav.TripPlanning ? 1 << 29 : 0;
            k |= m_Nav.Path != null && m_Nav.Path.HasRoute ? 2 : 0;
            k |= (int)m_Nav.LastStatus << 2;
            return k ^ (m_Nav.Path != null ? m_Nav.Path.Version << 8 : 0) ^ (m_Nav.Pin.GetHashCode() << 3) ^
                (m_Nav.TripNotice?.GetHashCode() ?? 0) ^ (m_Nav.CargoOfferStatus?.GetHashCode() ?? 0) ^
                (m_Nav.ActiveCargoId?.GetHashCode() ?? 0);
        }

        /// <summary>Bottom panel text and buttons for the current state; panel width fits the safe area.</summary>
        void Relayout()
        {
            Vector2 safe = m_View.SizeUnits;
            float pw = Mathf.Min(1240f, safe.x - 2f * Margin);
            var prt = (RectTransform)m_Panel.transform;
            prt.anchoredPosition = new Vector2(0f, Margin);
            m_DisplayedPath = m_Nav.Path;
            bool route = m_Nav.Path != null && m_Nav.Path.HasRoute;
            string dest = m_Nav.HasPin ? m_Nav.NameOf(m_Nav.PinName) : "";
            if (dest.Length == 0) dest = NavText.Unnamed;
            string title, sub = "";
            bool timed = false;
            m_ShowTripProgress = false;
            m_PrimaryAction = null; m_SecondaryAction = null;
            string pl = null, sl = null;
            var st = m_Nav.LastStatus;
            if (m_Nav.TripNotice != null) { title = NavText.CargoInterrupted; sub = m_Nav.TripNotice; }
            else if (st == PlanStatus.GoalOffRoad) { title = NavText.OffRoad; }
            else if (!m_Nav.HasPin) { title = NavText.TapHint; }
            else if (route)
            {
                // A new pin can be selected before the local path is recalculated.
                timed = m_Nav.Trip?.HasTimedHgv ?? (m_DisplayedPath.Destination == m_Nav.PinOnRoad &&
                    NavTrip.UsesTimedHgv(m_Nav.Graph, m_DisplayedPath));
                title = NavText.Destination + ": " + NavLayout.Abbreviate(dest);
                if (m_Nav.Trip != null)
                {
                    m_ShowTripProgress = true;
                    m_TripDetail = "";
                    if (m_Nav.TripPlanning) m_TripDetail = NavText.TripPlanning;
                    else if (m_Nav.Path.RestrCount > 0)   // ADR 0307: say which limit, not only that there is one
                        m_TripDetail = NavText.Restriction.ToLowerInvariant() + ": " + NavText.Describe(m_Nav.Path.Restr[0]);
                    else if (m_Nav.Trip.RelaxedCount > 0) m_TripDetail = NavText.TripRelaxed;
                }
                else
                {
                    m_B.Clear(); NavDraw.AppendDistance(m_B, m_Nav.Path.Length);
                    int min = Mathf.Max(1, Mathf.RoundToInt(m_Nav.Path.CostSeconds / 60f));
                    sub = m_B.ToString() + " · " + NavText.About + " " + min + " " + NavText.Minutes;
                }
                pl = NavText.Drive; m_PrimaryAction = Close;
                sl = NavText.ClearRoute; m_SecondaryAction = ClearRoute;
            }
            else
            {
                title = NavText.Destination + ": " + NavLayout.Abbreviate(dest);
                m_B.Clear(); NavDraw.AppendDistance(m_B, Vector2.Distance(m_Nav.Position, m_Nav.PinOnRoad));
                sub = m_B.ToString() + " " + NavText.StraightLine;
                if (st == PlanStatus.GoalOffReach) sub = NavText.OffReach;
                else if (m_Nav.TripPlanning) sub = NavText.TripPlanning;
                else if (st == PlanStatus.NoPath) sub = NavText.NoPath;
                else if (st == PlanStatus.StartOffRoad) sub = NavText.StartOffRoad;
                else if (st == PlanStatus.AlreadyThere) sub = NavText.AlreadyThere;
                if (m_Nav.Trip?.Failed != true) { pl = NavText.PlanRoute; m_PrimaryAction = PlanRoute; }
                sl = NavText.ClearPin; m_SecondaryAction = ClearRoute;
            }
            bool activeCargoRoute = !string.IsNullOrEmpty(m_Nav.ActiveCargoId) && m_Nav.RestoreCargoRoute != null &&
                (m_Nav.Trip == null || !m_Nav.Trip.Strict);
            if (activeCargoRoute)
            {
                if (pl == null) { pl = NavText.RestoreCargoRoute; m_PrimaryAction = () => { m_Nav.RestoreCargoRoute?.Invoke(); m_StateKey = int.MinValue; m_Dirty = true; }; }
                else if (sl == null) { sl = NavText.RestoreCargoRoute; m_SecondaryAction = () => { m_Nav.RestoreCargoRoute?.Invoke(); m_StateKey = int.MinValue; m_Dirty = true; }; }
            }
            else if (m_Nav.Trip != null && m_Nav.Trip.Strict && m_SecondaryAction == ClearRoute)
            {
                // Do not let "Clear route" wipe the active delivery GPS line and strand the job (P0-2).
                sl = null;
                m_SecondaryAction = null;
            }
            m_Title.text = title;
            if (m_ShowTripProgress) RefreshTripProgress(force: true);
            else m_Sub.text = sub;
            m_DisplayedTripIds = m_Nav.TripIds;
            bool trips = m_Nav.Trip != null || (m_Nav.TripIds != null && m_Nav.TripIds.Length > 0 && m_Nav.RequestTrip != null);
            m_Trip.gameObject.SetActive(trips);
            if (trips)
            {
                var active = m_Nav.Trip;
                m_Trip.interactable = m_Nav.RequestTrip != null && (active == null ||
                    (m_DisplayedTripIds != null && System.Array.IndexOf(m_DisplayedTripIds, active.Id) >= 0));
                m_TripLabel.text = NavText.TripButton + ": " + (active != null ? active.Label : NavText.TripNone);
            }
            m_OfferStatus.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(m_Nav.CargoOfferStatus));
            m_OfferStatus.text = m_Nav.CargoOfferStatus;
            bool two = pw >= 900f;   // buttons beside the text, otherwise the text gets the top row
            SetBtn(m_Primary, m_PrimaryLabel, pl, new Vector2(-Margin - 280f, 22f));
            SetBtn(m_Secondary, m_SecondaryLabel, sl, new Vector2(-Margin - 280f - 16f - 240f, 22f));
            float textW = pl == null ? pw - 2f * Margin : two ? pw - 2f * Margin - 560f : pw - 2f * Margin;
            m_TimedHgv.text = timed ? NavText.TimedHgv : "";
            var warning = m_TimedHgv.rectTransform;
            warning.anchorMin = warning.anchorMax = warning.pivot = new Vector2(0f, 1f);
            warning.anchoredPosition = new Vector2(Margin, -12f);
            warning.sizeDelta = new Vector2(pw - 2f * Margin, 0f);
            float extra = timed ? Mathf.Ceil(m_TimedHgv.preferredHeight) + 12f : 0f;
            warning.sizeDelta = new Vector2(pw - 2f * Margin, extra);
            prt.sizeDelta = new Vector2(pw, PanelH + extra);
            int capacity = Mathf.Clamp(Mathf.FloorToInt((safe.y - 3 * Margin - 276f - PanelH - extra) / VisitHeight) - 1, 0, m_Rows.Length);
            if (capacity != m_Capacity)
            {
                m_Capacity = capacity;
                CentreVisits();
            }
            SyncVisits();
            var trt = (RectTransform)m_Title.transform;
            trt.anchorMin = trt.anchorMax = new Vector2(0f, 1f); trt.pivot = new Vector2(0f, 1f);
            trt.anchoredPosition = new Vector2(Margin, -18f - extra); trt.sizeDelta = new Vector2(textW, 44f);
            var srt = (RectTransform)m_Sub.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0f, 1f); srt.pivot = new Vector2(0f, 1f);
            srt.anchoredPosition = new Vector2(Margin, -64f - extra); srt.sizeDelta = new Vector2(textW, 36f);
            m_Dirty = true;
        }

        void RefreshTripProgress(bool force = false)
        {
            // ADR 0302: compare display precision using the same distance formatter as the other navigation views.
            var g = m_Nav.Guidance;
            bool dock = m_Nav.DeliveryDock.HasValue;
            bool arrived = dock || (g.HasRoute && g.Arrived && !m_Nav.TripPlanning && !m_Nav.Trip.Failed);
            m_B.Clear();
            if (g.HasRoute && !arrived && float.IsFinite(g.RemainingM))
                NavDraw.AppendDistance(m_B, g.RemainingM);
            int minutes = m_B.Length > 0 && float.IsFinite(g.RemainingSeconds) && g.RemainingSeconds > 0f
                ? string.IsNullOrEmpty(m_Nav.ActiveCargoId) ? Mathf.Max(1, Mathf.RoundToInt(g.RemainingSeconds / 60f))
                    : m_Nav.MinutesLeft(g.RemainingSeconds)
                : 0;
            bool distanceChanged = !m_B.Chars.AsSpan(0, m_B.Length).SequenceEqual(m_TripDistance.AsSpan());
            if (!force && !distanceChanged && minutes == m_TripMinutes && arrived == m_TripArrived && dock == m_ShowDock) return;
            m_ShowDock = dock;

            if (distanceChanged) m_TripDistance = m_B.ToString();
            m_TripMinutes = minutes;
            m_TripArrived = arrived;

            string sub = dock ? NavText.DockTarget : arrived ? NavText.Arrived : "";
            if (m_TripDistance.Length > 0) sub = NavText.Remaining + " " + m_TripDistance;
            if (minutes > 0) sub += " · " + NavText.About + " " + minutes + " " + NavText.Minutes;
            if (m_TripDetail.Length > 0) sub = sub.Length > 0 ? sub + " · " + m_TripDetail : m_TripDetail;
            m_Sub.text = sub;
        }

        static void SetBtn(Button b, Text label, string text, Vector2 pos)
        {
            bool on = text != null;
            if (b.gameObject.activeSelf != on) b.gameObject.SetActive(on);
            if (!on) return;
            label.text = text;
            var rt = (RectTransform)b.transform;
            rt.anchoredPosition = pos;
        }

        /// <summary>Redraws the map now (captures, tests).</summary>
        public void DrawNow() => DrawMap(null);

        void DrawMap(Skins.Skin skin)
        {
            if (m_Canvas == null) return;
            m_Dirty = false; m_RedrawT = 0f;
            bool night = skin == null ? m_Nav.Night : skin.Data.darkMap;
            var pal = night ? P.NavNight : P.NavDay;
            if (skin != null) pal.Route = skin.Accent;
            if (m_Under == null || m_UnderNight != night || m_UnderVer != m_Nav.MapVersion) { m_Under = m_Nav.StaticMap(night); m_UnderNight = night; m_UnderVer = m_Nav.MapVersion; m_Canvas.SetUnderlay(m_Under); }   // ADR 0300
            var d = m_Canvas;
            float W = m_DesignSize.x, H = m_DesignSize.y;
            var xf = Xf();
            d.Begin();
            if (m_Under != null) d.DrawUnderlay(m_Nav.UnderlayMatrix(xf.Matrix()), m_Zoom * d.Scale);
            Labels(d, xf, night, pal, W, H);
            var path = m_Nav.Path;
            if (path != null && path.HasRoute)
            {
                float w = Mathf.Clamp(m_Zoom * 7f, 6f, 14f);
                NavDraw.Route(d, path, 0, path.Points[0], xf, w, pal.RouteCasing, pal.Route, W, H);
                Vector2 fp = xf.ToScreen(m_Nav.DeliveryDock ?? path.Points[path.Count - 1]);
                NavDraw.Flag(d, fp.x, fp.y, 40f, pal.Arrow, P.TellRed);
            }
            else if (m_Nav.DeliveryDock.HasValue || m_Nav.HasPin)
            {
                Vector2 pp = xf.ToScreen(m_Nav.DeliveryDock ?? m_Nav.PinOnRoad);
                NavDraw.Pin(d, pp.x, pp.y, 46f, P.TellRed, pal.LimitFace, pal.ArrowEdge);
            }
            NavDraw.RestrictionMarkers(d, m_B, m_Nav, xf, 19f, 15f, W, H, 0f, pal);   // ADR 0307
            if (m_Nav.HasPosition)
            {
                Vector2 tp = xf.ToScreen(m_Nav.Position);
                NavDraw.TruckArrow(d, tp.x, tp.y, m_Nav.HeadingDeg, 24f, pal.Arrow, pal.ArrowEdge);
            }
            // Scale bar and attribution, bottom left above the panel (inside the safe area).
            Rect safe = SafeDesignRect();
            float by = safe.yMax - ((RectTransform)m_Panel.transform).rect.height - Margin - 16f;
            ScaleBar(d, safe.xMin + Margin, by - 26f, pal);
            d.Text(NavText.Attribution, safe.xMin + Margin, by, 16f, night ? pal.BarSub : new Color32(70, 72, 76, 255));
            d.End(pal.Bg);
        }

        Rect SafeDesignRect()
        {
            var s = m_SafeRt;
            Vector2 a = s.anchorMin, b = s.anchorMax;
            // y down in design px.
            return Rect.MinMaxRect(a.x * m_DesignSize.x, (1f - b.y) * m_DesignSize.y, b.x * m_DesignSize.x, (1f - a.y) * m_DesignSize.y);
        }

        void ScaleBar(DisplayCanvas d, float x, float y, in P.Nav pal)
        {
            // Largest of 1-2-5 x 10^n metres that fits in 160 design px.
            float maxM = 160f / m_Zoom, m = 1f;
            float[] steps = s_Steps;
            for (int i = 0; i < steps.Length; i++) if (steps[i] <= maxM) m = steps[i];
            float len = m * m_Zoom;
            Color32 c = pal.Arrow;
            d.Rect(x, y, len, 4f, c);
            d.Rect(x, y - 8f, 3f, 12f, c);
            d.Rect(x + len - 3f, y - 8f, 3f, 12f, c);
            m_B.Clear();
            NavDraw.AppendDistance(m_B, m);
            d.Text(m_B, x + len + 10f, y + 6f, 15f, c);
        }

        static readonly float[] s_Steps = { 10f, 20f, 50f, 100f, 200f, 500f, 1000f, 2000f };

        // ------------------------------------------------------------------ street names

        void Labels(DisplayCanvas d, in MapXf xf, bool night, in P.Nav pal, float W, float H)
        {
            var map = m_Nav.Map;
            if (map == null || m_Zoom < 0.25f) return;
            if (m_RoadOrder == null || m_LabelMap != map)      // ADR 0300: the map changes with the streamed tile
            {
                m_LabelMap = map;
                BuildChains(map);
                m_NameAt = new Vector2[map.Names.Length];
                m_NameN = new byte[map.Names.Length];
            }
            System.Array.Clear(m_NameN, 0, m_NameN.Length);
            m_PlacedCount = 0;
            Color32 fg = night ? new Color32(200, 202, 206, 255) : new Color32(52, 54, 58, 255);
            Color32 halo = night ? pal.Bg : new Color32(250, 250, 246, 255);
            foreach (int i in m_RoadOrder)
            {
                int nm = m_ChainName[i];
                if (nm == 0 || m_NameN[nm] >= 3) continue;
                if (m_ChainClass[i] == 0 && m_Zoom < 0.9f) continue;   // minor names only when zoomed in
                // Longest nearly straight visible run of the street chain (direction within 15° of the run's first segment).
                float best = 0f; Vector2 ba = default, bb = default;
                int k0 = m_ChainStart[i], k1 = m_ChainStart[i + 1];
                Vector2 runA = default, runDir = default, prev = default;
                float runLen = 0f;
                for (int k = k0; k < k1; k++)
                {
                    Vector2 q = xf.ToScreen(m_ChainPts[k]);
                    bool inside = q.x > 30f && q.x < W - 30f && q.y > 30f && q.y < H - 30f;
                    if (k > k0)
                    {
                        Vector2 seg = q - prev;
                        float sl = seg.magnitude;
                        bool cont = inside && runLen > 0f && sl > 1e-3f && Vector2.Dot(seg / sl, runDir) > 0.966f;
                        if (cont) runLen += sl;
                        else if (inside && sl > 1e-3f && prev.x > 30f && prev.x < W - 30f && prev.y > 30f && prev.y < H - 30f)
                        { runA = prev; runDir = seg / sl; runLen = sl; }
                        else runLen = 0f;
                        if (runLen > 0f && runLen * runLen > best) { best = runLen * runLen; ba = runA; bb = q; }
                    }
                    prev = q;
                }
                if (best <= 0f) continue;
                string text = NavLayout.Abbreviate(map.Names[nm]);
                float size = m_ChainClass[i] >= 2 ? 19f : 17f;
                float tw = d.Measure(text, size);
                if (Mathf.Sqrt(best) < tw + 24f) continue;
                Vector2 c = (ba + bb) * 0.5f;
                if (m_NameN[nm] > 0 && (m_NameAt[nm] - c).sqrMagnitude < 420f * 420f) continue;
                float ang = Mathf.Atan2(bb.y - ba.y, bb.x - ba.x) * Mathf.Rad2Deg;
                if (ang > 90f) ang -= 180f; else if (ang < -90f) ang += 180f;
                // Axis-aligned box of the rotated label.
                float ca = Mathf.Abs(Mathf.Cos(ang * Mathf.Deg2Rad)), sa = Mathf.Abs(Mathf.Sin(ang * Mathf.Deg2Rad));
                float hw = (tw * ca + size * sa) * 0.5f + 4f, hh = (tw * sa + size * ca) * 0.5f + 4f;
                var box = new Vector4(c.x - hw, c.y - hh, c.x + hw, c.y + hh);
                if (Overlaps(box)) continue;
                if (m_PlacedCount < m_Placed.Length) m_Placed[m_PlacedCount++] = box;
                m_NameAt[nm] = c; m_NameN[nm]++;
                const float o = 1.6f;
                d.TextRotated(text, c.x - o, c.y, ang, size, halo); d.TextRotated(text, c.x + o, c.y, ang, size, halo);
                d.TextRotated(text, c.x, c.y - o, ang, size, halo); d.TextRotated(text, c.x, c.y + o, ang, size, halo);
                d.TextRotated(text, c.x, c.y, ang, size, fg);
            }
        }

        Vector2[] m_ChainPts;
        int[] m_ChainStart;
        ushort[] m_ChainName;
        byte[] m_ChainClass;

        /// <summary>
        /// Joins the map's road polylines (split at every junction) into street chains - consecutive pieces with the same
        /// name meeting end to end - so a label can use a long straight stretch of the street. Built once per map open.
        /// </summary>
        void BuildChains(NavMapData map)
        {
            int n = map.RoadCount;
            var used = new bool[n];
            var byEnd = new System.Collections.Generic.Dictionary<long, System.Collections.Generic.List<int>>();
            long Key(Vector2 p, int name) => ((long)Mathf.RoundToInt(p.x * 2f) * 73856093L) ^ ((long)Mathf.RoundToInt(p.y * 2f) * 19349663L) ^ ((long)name << 40);
            void Index(Vector2 p, int name, int road)
            {
                long k = Key(p, name);
                if (!byEnd.TryGetValue(k, out var l)) byEnd[k] = l = new System.Collections.Generic.List<int>(2);
                l.Add(road);
            }
            for (int i = 0; i < n; i++)
            {
                if (map.RoadName[i] == 0 || map.RoadStart[i + 1] - map.RoadStart[i] < 2) continue;
                Index(map.RoadPoints[map.RoadStart[i]], map.RoadName[i], i);
                Index(map.RoadPoints[map.RoadStart[i + 1] - 1], map.RoadName[i], i);
            }
            var pts = new System.Collections.Generic.List<Vector2>(map.RoadPoints.Length);
            var starts = new System.Collections.Generic.List<int>();
            var names = new System.Collections.Generic.List<ushort>();
            var classes = new System.Collections.Generic.List<byte>();
            var chain = new System.Collections.Generic.List<Vector2>(256);
            int Next(Vector2 end, int name)
            {
                if (!byEnd.TryGetValue(Key(end, name), out var l)) return -1;
                foreach (int r in l) if (!used[r]) return r;
                return -1;
            }
            void Append(int r, bool atEnd)
            {
                used[r] = true;
                int a = map.RoadStart[r], b = map.RoadStart[r + 1] - 1;
                Vector2 tail = atEnd ? chain[chain.Count - 1] : chain[0];
                bool fwd = (map.RoadPoints[a] - tail).sqrMagnitude <= (map.RoadPoints[b] - tail).sqrMagnitude;
                if (atEnd) { if (fwd) for (int k = a + 1; k <= b; k++) chain.Add(map.RoadPoints[k]); else for (int k = b - 1; k >= a; k--) chain.Add(map.RoadPoints[k]); }
                else { if (fwd) for (int k = a + 1; k <= b; k++) chain.Insert(0, map.RoadPoints[k]); else for (int k = b - 1; k >= a; k--) chain.Insert(0, map.RoadPoints[k]); }
            }
            for (int i = 0; i < n; i++)
            {
                if (used[i] || map.RoadName[i] == 0 || map.RoadStart[i + 1] - map.RoadStart[i] < 2) continue;
                int name = map.RoadName[i];
                byte cls = map.RoadClass[i];
                used[i] = true;
                chain.Clear();
                for (int k = map.RoadStart[i]; k < map.RoadStart[i + 1]; k++) chain.Add(map.RoadPoints[k]);
                for (int r; (r = Next(chain[chain.Count - 1], name)) >= 0;) { Append(r, true); cls = (byte)Mathf.Max(cls, map.RoadClass[r]); }
                for (int r; (r = Next(chain[0], name)) >= 0;) { Append(r, false); cls = (byte)Mathf.Max(cls, map.RoadClass[r]); }
                starts.Add(pts.Count); names.Add((ushort)name); classes.Add(cls);
                pts.AddRange(chain);
            }
            starts.Add(pts.Count);
            m_ChainPts = pts.ToArray(); m_ChainStart = starts.ToArray(); m_ChainName = names.ToArray(); m_ChainClass = classes.ToArray();
            m_RoadOrder = new int[m_ChainName.Length];
            for (int i = 0; i < m_RoadOrder.Length; i++) m_RoadOrder[i] = i;
            var cl = m_ChainClass;
            System.Array.Sort(m_RoadOrder, (a, b) => cl[b].CompareTo(cl[a]));
        }

        bool Overlaps(Vector4 b)
        {
            for (int i = 0; i < m_PlacedCount; i++)
            {
                var p = m_Placed[i];
                if (b.x < p.z && b.z > p.x && b.y < p.w && b.w > p.y) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ uGUI helpers

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static Text Label(Transform parent, string name, string text, int size, TextAnchor anchor, Color c)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = UiFonts.Default; t.fontSize = size; t.alignment = anchor; t.color = c; t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        /// <param name="corner">Anchor and pivot (0/1 per axis); <paramref name="pos"/> = offset of the button's lower-left
        /// corner from that anchor... expressed as anchoredPosition with pivot (0,0).</param>
        Button Btn(Transform parent, string name, Vector2 corner, Vector2 pos, Vector2 size, string text, int fontSize, Color bg,
            UnityEngine.Events.UnityAction onClick, out Text label)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = corner; rt.pivot = Vector2.zero;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = rt.gameObject.AddComponent<Image>(); img.color = bg;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors; cb.highlightedColor = Color.white; cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f); cb.selectedColor = Color.white; b.colors = cb;
            b.onClick.AddListener(onClick);
            UiFocus.Decorate(b, Close);
            label = Label(rt, "Label", text, fontSize, TextAnchor.MiddleCenter, k_Text);
            Stretch((RectTransform)label.transform);
            return b;
        }
    }

    // Let uGUI handle d-pad/stick repeat and move focus out at the ends of the list.
    public sealed class VisitButton : Button, IScrollHandler
    {
        internal FullMapView owner;

        public override void OnMove(AxisEventData e)
        {
            int step = e.moveDir == MoveDirection.Down ? 1 : e.moveDir == MoveDirection.Up ? -1 : 0;
            if (step != 0 && owner.ScrollVisits(step)) e.Use();
            else base.OnMove(e);
        }

        public void OnScroll(PointerEventData e)
        {
            if (e.scrollDelta.y != 0) owner.ScrollVisits(e.scrollDelta.y > 0 ? -1 : 1);
        }
    }

    /// <summary>Map gestures: one finger pans, two fingers pinch-zoom (and pan), mouse wheel zooms, a short tap sets the pin.</summary>
    public sealed class MapGestures : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IScrollHandler
    {
        public FullMapView owner;
        /// <summary>A press that moved less than this [screen px] and lasted less than <see cref="TapS"/> is a tap. WORKING_VALUES.</summary>
        public const float TapMovePx = 18f, TapS = 0.45f;

        readonly int[] m_Id = { int.MinValue, int.MinValue };
        readonly Vector2[] m_Pos = new Vector2[2];
        int m_Count;
        bool m_Multi;
        float m_DownT, m_Moved;

        public void OnPointerDown(PointerEventData e)
        {
            if (m_Count >= 2) return;
            int slot = m_Id[0] == int.MinValue ? 0 : 1;
            m_Id[slot] = e.pointerId; m_Pos[slot] = e.position;
            m_Count++;
            if (m_Count == 1) { m_Multi = false; m_Moved = 0f; m_DownT = Time.unscaledTime; }
            else m_Multi = true;
        }

        public void OnDrag(PointerEventData e)
        {
            int slot = e.pointerId == m_Id[0] ? 0 : e.pointerId == m_Id[1] ? 1 : -1;
            if (slot < 0 || owner == null) return;
            float k = owner.PixelsToDesign;
            if (m_Count == 2)
            {
                int other = 1 - slot;
                Vector2 a0 = m_Pos[slot], b = m_Pos[other], a1 = e.position;
                float d0 = Vector2.Distance(a0, b), d1 = Vector2.Distance(a1, b);
                Vector2 mid0 = (a0 + b) * 0.5f, mid1 = (a1 + b) * 0.5f;
                if (d0 > 4f) owner.ZoomAbout(owner.ScreenToDesign(mid1, e.pressEventCamera), d1 / d0);
                Vector2 dm = mid1 - mid0;
                owner.Pan(new Vector2(dm.x, -dm.y) * k);
            }
            else
            {
                owner.Pan(new Vector2(e.delta.x, -e.delta.y) * k);
            }
            m_Moved += e.delta.magnitude;
            m_Pos[slot] = e.position;
        }

        public void OnPointerUp(PointerEventData e)
        {
            int slot = e.pointerId == m_Id[0] ? 0 : e.pointerId == m_Id[1] ? 1 : -1;
            if (slot < 0) return;
            m_Id[slot] = int.MinValue;
            m_Count--;
            if (m_Count == 0)
            {
                if (!m_Multi && m_Moved < TapMovePx && Time.unscaledTime - m_DownT < TapS && owner != null)
                    owner.TapAt(owner.ScreenToDesign(e.position, e.pressEventCamera));
                m_Multi = false;
            }
        }

        public void OnScroll(PointerEventData e)
        {
            if (owner == null) return;
            owner.ZoomAbout(owner.ScreenToDesign(e.position, e.enterEventCamera), e.scrollDelta.y > 0f ? 1.25f : 0.8f);
        }

        void OnDisable() { m_Id[0] = m_Id[1] = int.MinValue; m_Count = 0; }
    }
}
