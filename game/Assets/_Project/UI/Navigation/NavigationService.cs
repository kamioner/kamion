using System.Globalization;
using Game.Core.Navigation;
using Game.UI.CabDisplays;
using UnityEngine;

namespace Game.UI.Navigation
{
    /// <summary>
    /// The truck's GPS (ADR 0150): routing graph of the region, destination pin, planned route, guidance and automatic
    /// re-planning after leaving the route. One per driving session; the full map, the HUD minimap and the cab navigation
    /// screen read it. Position from the truck transform in the region frame (x = east, z = north, ADR 0003).
    /// - Per frame: tracking (projection, next manoeuvre, off-route timer) - zero GC (EditMode + PlayMode tests).
    /// - Re-plan (A*, bounded expansions per Update) only when off the route for <see cref="RouteTracker.RerouteHoldS"/>.
    /// - The destination survives a restart / killed process (PlayerPrefs per region, written when it changes).
    /// </summary>
    [DefaultExecutionOrder(90)]
    public sealed class NavigationService : MonoBehaviour
    {
        const string PrefPrefix = "nav.dest.";
        /// <summary>ADR 0302: id of the active multi-tile trip (survives a restart; "-" = none chosen).</summary>
        public const string TripPref = "nav.trip";

        public Transform truck;
        public Rigidbody truckBody;
        [Tooltip("Region root of the navigation data; null = world frame")] public Transform regionFrame;
        public string regionId = "";
        /// <summary>Night palette (dipped beam on); set by the installer from the cab screens.</summary>
        public System.Func<bool> NightSource;

        RouteGraph m_Graph;
        RoutePlanner m_Planner;
        readonly RouteWorkQueue m_Work = new RouteWorkQueue(256); // WORKING_VALUE, expansions per frame
        int m_WorkLeg;
        RoutePath m_Path;
        readonly RouteTracker m_Tracker = new RouteTracker();
        NavGuidance m_Guide;
        /// <summary>GPS voice announcements + the NAVVOICE evidence log (on with launch argument <c>-nav_log &lt;s&gt;</c>).</summary>
        public readonly NavVoiceAnnouncer Voice = new NavVoiceAnnouncer();
        public NavVoicePlayer VoicePlayer { get; set; }
        public bool VoiceBusy => VoicePlayer && (VoicePlayer.Speaking || VoicePlayer.Pending ||
            VoicePlayer.Queue.Count > 0 || VoicePlayer.Duck01 > 0f);
        NavMapData m_Map;
        readonly System.Collections.Generic.List<NavMapData> m_Drawn = new System.Collections.Generic.List<NavMapData>();
        NavMapData[] m_Neighbours = System.Array.Empty<NavMapData>();
        Mesh m_StaticDay, m_StaticNight;
        // The resident tiles share one road mesh. Its coordinate frame may differ
        // from the live GPS frame after crossing into an already drawn neighbour.
        NavMapData m_StaticBase;
        Vector2 m_StaticOffset;

        public Matrix4x4 UnderlayMatrix(Matrix4x4 view)
        {
            view.m03 += view.m00 * m_StaticOffset.x + view.m01 * m_StaticOffset.y;
            view.m13 += view.m10 * m_StaticOffset.x + view.m11 * m_StaticOffset.y;
            return view;
        }
        float m_StreetT;
        ushort m_Street;
        NoReturnWarning m_NoReturn;
        float m_RestoreAt = -1f;
        bool m_TestPose;
        Vector2 m_RestoreGoal;
        NavTrip m_Trip;
        bool m_TripPlanning;

        /// <summary>ADR 0302: EPSG:2180 origin of the current region frame (streaming; 0 without). Set by
        /// <see cref="StartTrip"/>, moved by every <see cref="SwitchRegion"/> (old origin - oldToNew).</summary>
        public double AnchorX, AnchorY;
        public Vector2? DeliveryDock { get; set; }
        /// <summary>The settlement or its pickup instructions own the HUD until dismissed or accepted.</summary>
        public bool ShowingFinale { get; set; }
        public Vector2? ReverseStart { get; set; }
        public float ReverseHeadingDeg { get; set; }
        /// <summary>ADR 0302: multi-tile trip (route over several streamed tiles) or null.</summary>
        public NavTrip Trip => m_Trip;
        public bool TripPlanning => m_TripPlanning;
        public string TripNotice { get; private set; }
        /// <summary>ADR 0302: trips offered in the map UI (ids / labels) and the request to start one (null id = none);
        /// set by the streaming follower (Gameplay), empty without streaming.</summary>
        public string[] TripIds = System.Array.Empty<string>(), TripLabels = System.Array.Empty<string>();
        public System.Action RefreshTripChoices;
        public System.Action StopTripChoiceRefresh;
        public bool TripChoicesPlanning { get; set; }
        public string CargoOfferStatus { get; set; }
        // EPSG:2180 point used to qualify the current batch, independent of an active trip.
        public double OfferX, OfferY;
        public System.Action<string> RequestTrip;
        public System.Action<string> RequestMemoryTrip;
        public System.Func<(NavTripData job, double toEdgeM)> NearbyPickup;
        public System.Action<NavTripData> GuideToPickup;
        public System.Func<string, (decimal? lastPayment, decimal? bonus)> OfferHistory;
        public System.Action EnableGps;
        // Keep tracking for streaming, road warnings and the dock while driver guidance is off.
        public bool WithoutGps { get; set; }
        public bool GpsKeyInUse { get; set; }
        public System.Action RestoreCargoRoute;
        public System.Action AbandonCargo;
        public string ActiveCargoId;
        public double CourseSeconds, YardSeconds;
        public bool CourseFromStart, ReadyToUnload;
        public int MinutesLeft(float gpsSeconds) => string.IsNullOrEmpty(ActiveCargoId)
            ? Mathf.CeilToInt(gpsSeconds / 60f)
            : DeliveryDock.HasValue && ReadyToUnload ? 0
            : Skins.CoursePreview.MinutesLeft(ActiveCargoId, DeliveryDock.HasValue ? 0 : gpsSeconds, YardSeconds);
        /// <summary>Short landmark line taking the place of a distant turn until the next announcement.</summary>
        public string DispatcherLine { get; set; }
        public bool GuideVisible { get; set; }
        public bool LocalInstruction => DeliveryDock.HasValue || GuideVisible;
        public bool ShowTurn => !WithoutGps && !LocalInstruction && DispatcherLine == null;

        /// <summary>ADR 0307 (D91): the combination the road limits are compared with. The weight follows
        /// <see cref="WeightKgSource"/> (mass of the vehicle model) when set; height / length / axle load = constants.</summary>
        public TruckLimits Truck = TruckLimits.Default;
        public System.Func<double> WeightKgSource;
        /// <summary>ADR 0307: limited stretch (height / weight / axle load / length below the combination) within
        /// <see cref="RestrictionScout.WarnM"/> before the truck - on the route, or straight on along the road without one.
        /// The game warns (GPS strip, map marker, HUD tile); it never blocks the drive.</summary>
        public struct RestrictionWarning
        {
            public bool Active, OnRoute;
            public float DistM;
            public RouteRestriction R;
        }
        public RestrictionWarning Restriction => m_Restr;
        /// <summary>Times a warning became active (diagnostics / tests).</summary>
        public int RestrictionWarnings { get; private set; }
        RestrictionWarning m_Restr;
        float m_ScoutT;
        bool m_RestrOnLogged;
        const float ScoutPeriodS = 0.25f;

        public RouteGraph Graph => m_Graph;
        public NavMapData Map => m_Map;
        /// <summary>The planned route: the multi-tile trip's combined path when a trip is active (ADR 0302).</summary>
        public RoutePath Path => m_Trip != null && !m_Trip.Failed && m_Trip.Combined != null ? m_Trip.Combined : m_Path;
        public NavGuidance Guidance => m_Guide;
        bool HasDrivingDestination => m_Guide.HasRoute || m_Trip != null || m_RestoreAt >= 0f;
        public bool ShowNoReturnWarning => HasPosition && !HasDrivingDestination && m_NoReturn.Visible(Time.unscaledTime);
        public bool Ready => m_Graph != null && m_Map != null;
        public bool Night => NightSource != null && NightSource();
        /// <summary>ADR 0300: bumped whenever the static mesh changes (different resident tiles); map views re-fetch
        /// <see cref="StaticMap"/> when it differs from the version they baked.</summary>
        public int MapVersion { get; private set; }
        /// <summary>Number of neighbours included in the resident map.</summary>
        public int NeighbourCount => m_Neighbours.Length;

        public bool HasPin { get; private set; }
        public Vector2 Pin { get; private set; }
        public Vector2 PinOnRoad { get; private set; }
        public ushort PinName { get; private set; }
        public PlanStatus LastStatus { get; private set; } = PlanStatus.Ok;
        /// <summary>Time of the last automatic re-plan (unscaled), for the "new route" note on the banner.</summary>
        public float LastRerouteTime { get; private set; } = -100f;
        public int RerouteCount { get; private set; }
        /// <summary>Wall time of the last plan [ms].</summary>
        public double LastPlanMs { get; private set; }

        public Vector2 Position { get; private set; }
        public float HeadingDeg { get; private set; }
        public float SpeedMs { get; private set; }
        public bool HasPosition { get; private set; }
        /// <summary>Street under the truck (route name when on the route, else nearest road, refreshed twice a second).</summary>
        public ushort CurrentStreet => m_Guide.HasRoute && m_Guide.OnRoute ? m_Guide.CurrentName
            : m_Trip != null ? m_Trip.MapCurrentName(m_Street) : m_Street;

        public static NavigationService Install(GameObject host, Transform truck, Rigidbody body, Transform regionFrame, string regionId)
        {
            if (!host.TryGetComponent(out NavigationService s)) s = host.AddComponent<NavigationService>();
            s.truck = truck; s.truckBody = body; s.regionFrame = regionFrame; s.regionId = regionId ?? "";
            s.Init();
            return s;
        }

        public void Init()
        {
            Voice.LogEnabled = NavLogRequested();
            m_Graph = RouteGraph.Load(regionId);
            m_NoReturn = default;
            m_Map = NavMapData.Load(regionId);
            if (m_Graph == null) { Debug.LogWarning("[NAV] no routing graph for region '" + regionId + "'"); return; }
            m_Planner = new RoutePlanner(m_Graph);
            m_Path = RoutePath.For(m_Graph);
            m_Tracker.Reset();
            Sample(0f);
            // Restore the saved destination once the truck stands at its spawn (the bootstrap places it in Start).
            m_RestoreAt = -1f;
            if (TryLoadDestination(out Vector2 goal)) { m_RestoreGoal = goal; m_RestoreAt = 0.5f; }
            Debug.Log($"[NAV] ready region={regionId} nodes={m_Graph.NodeCount} edges={m_Graph.EdgeCount} restrictions={m_Graph.RestrFrom.Length} map={(m_Map != null)}");
        }

        /// <summary>True when the player was started with <c>-nav_log &lt;s&gt;</c>, s &gt; 0 (same argument as the GPS state log).</summary>
        public static bool NavLogRequested()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-nav_log" && float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float s) && s > 0f)
                    return true;
            return false;
        }

        void OnDestroy()
        {
            DestroyMesh(ref m_StaticDay); DestroyMesh(ref m_StaticNight);
        }

        static void DestroyMesh(ref Mesh m)
        {
            if (m == null) return;
            if (Application.isPlaying) Destroy(m); else DestroyImmediate(m);
            m = null;
        }

        /// <summary>Roads and buildings of the region (+ the resident neighbour tiles, ADR 0300) baked once per palette
        /// (region metres), shared by every map canvas.</summary>
        public Mesh StaticMap(bool night)
        {
            if (m_Map == null) return null;
            ref Mesh m = ref night ? ref m_StaticNight : ref m_StaticDay;
            if (m == null)
            {
                m_Drawn.Clear();
                m_Drawn.Add(m_StaticBase ?? m_Map);
                m_Drawn.AddRange(m_Neighbours);
                m = NavLayout.BuildStatic(m_Drawn, night ? DisplayPalette.NavNight : DisplayPalette.NavDay, 1.6f);
            }
            return m;
        }

        /// <summary>
        /// ADR 0300 (streaming): the GPS follows the tile under the truck. Loads the routing graph and the map of
        /// <paramref name="newRegionId"/>, measures the truck in <paramref name="frame"/> (that tile's root: region-local
        /// metres, moved by every origin rebase together with the truck) and keeps the destination when it lies on a road
        /// of the new tile: <paramref name="oldToNew"/> = old region origin - new region origin (EPSG:2180 metres) moves
        /// the pin into the new frame. False (nothing changed) when the tile has no routing graph. Allocates (tile event).
        /// </summary>
        public bool SwitchRegion(string newRegionId, Transform frame, Vector2 oldToNew, bool alreadyDrawn = false)
        {
            var g = RouteGraph.Load(newRegionId);
            if (g == null) return false;
            bool hadPin = HasPin && m_Trip == null;
            Vector2 pin = Pin + oldToNew;
            DeliveryDock += oldToNew;
            ReverseStart += oldToNew;
            AnchorX -= oldToNew.x; AnchorY -= oldToNew.y;
            m_Work.Cancel();
            m_Graph = g;
            m_StreetT = 0f;
            if (alreadyDrawn)
            {
                m_StaticBase ??= m_Map;
                m_StaticOffset += oldToNew;
            }
            else
            {
                m_Neighbours = System.Array.Empty<NavMapData>();
                InvalidateStatic();
            }
            m_Map = NavMapData.Load(newRegionId);
            m_Planner = new RoutePlanner(g);
            m_Path = RoutePath.For(g);
            m_Tracker.Reset();
            m_Guide = default;
            m_Guide.Next = -1;
            HasPin = false;
            m_RestoreAt = -1f;
            regionId = newRegionId;
            regionFrame = frame;
            Sample(0f);
            // ZC02-C: the no-return warning must not repeat when the tile changes inside the zone -
            // re-evaluate the state against the edge snapped in the new tile instead of resetting it.
            if (HasPosition)
                m_NoReturn.OnRegionSwitch(m_Graph, m_Graph.Snap(Position, 30f, out _, out _, out _));
            string pinNote;
            if (m_Trip != null)
            {
                // ADR 0302: the trip keeps its goal - re-expressed in the new frame, nothing re-planned
                m_Trip.SetCurrent(newRegionId, HasPosition ? Position : (Vector2?)null);
                if (m_Trip.Strict && m_Trip.Current < 0)
                {
                    InterruptCargo(NavText.CargoOffCorridor);
                    return true;
                }
                SetTripPin();
                if (m_Trip.Current >= 0 && !m_Trip.Failed && m_Trip.StepCount == 0) m_TripPlanning = true;
                RefreshTripLimits();
                // recomposed in the new frame (off the corridor too: the route stays drawn where it is)
                if (m_Trip.Combined != null && (!m_Trip.Strict || !m_TripPlanning)) m_Trip.Compose(AnchorX, AnchorY);
                m_Tracker.Update(Path, Position, HeadingDeg, SpeedMs, 0f, ref m_Guide);
                pinNote = m_Trip.Current >= 0
                    ? string.Format(CultureInfo.InvariantCulture, "trip {0} kept (leg {1}/{2}, remaining {3:F0} m, ETA {4:F0} s)",
                        m_Trip.Id, m_Trip.Current + 1, m_Trip.Legs.Length, m_Guide.RemainingM, m_Guide.RemainingSeconds)
                    : "trip " + m_Trip.Id + " kept (tile off the corridor)";
            }
            else
            {
                if (hadPin && SetPin(pin)) PlanToPin();
                pinNote = HasPin ? "kept" : (hadPin ? "dropped (not in this tile)" : "none");
            }
            Debug.Log($"[NAV] region switched to {newRegionId} nodes={g.NodeCount} edges={g.EdgeCount} map={(m_Map != null)} pin={pinNote}");
            return true;
        }

        /// <summary>ADR 0300: neighbour tiles drawn around the current one (each already moved into the current frame,
        /// <see cref="NavMapData.Shifted"/>). Rebuilds the static map on the next <see cref="StaticMap"/> call.</summary>
        public void SetNeighbourMaps(System.Collections.Generic.IReadOnlyList<NavMapData> maps)
        {
            var a = new NavMapData[maps != null ? maps.Count : 0];
            for (int i = 0; i < a.Length; i++) a[i] = maps[i];
            m_Neighbours = a;
            InvalidateStatic();
        }

        void InvalidateStatic()
        {
            m_StaticBase = null;
            m_StaticOffset = Vector2.zero;
            DestroyMesh(ref m_StaticDay); DestroyMesh(ref m_StaticNight);
            MapVersion++;
        }

        void Update()
        {
            if (Game.UI.Skins.MainMenu.MainMenuScreen.Paused) return;
            if (m_Graph == null) return;
            float dt = Time.deltaTime;
            Sample(dt);
            if (m_RestoreAt >= 0f)
            {
                m_RestoreAt -= Time.unscaledDeltaTime;
                if (m_RestoreAt < 0f && HasPosition && m_Trip == null) { SetPin(m_RestoreGoal); PlanToPin(); }
            }
            AdvanceTripPlan();
            AdvanceReroute();
            m_Tracker.Update(Path, Position, HeadingDeg, SpeedMs, dt, ref m_Guide);
            if (m_Guide.NeedsReroute && HasPin)
            {
                if (!m_Work.Pending) BeginReroute();
                m_Tracker.ClearOffRoute();
            }
            if (!WithoutGps && !DeliveryDock.HasValue && Voice.Active && m_Guide.HasRoute && m_Guide.OnRoute)
                Voice.Update(m_Trip != null && m_Trip.Combined != null ? m_Trip.NamesGraph : m_Graph, Path, ref m_Guide, SpeedMs, Time.unscaledTime);
            UpdateRestriction(Time.unscaledDeltaTime);
            m_StreetT -= Time.unscaledDeltaTime;
            int e = -1;
            if (m_StreetT <= 0f && HasPosition)
            {
                m_StreetT = 0.5f;
                e = m_Graph.Snap(Position, 30f, out _, out _, out _);
                m_Street = e >= 0 ? m_Graph.EdgeName[e] : (ushort)0;
            }
            if (m_NoReturn.Sample(m_Graph, e, HasDrivingDestination, Time.unscaledTime) && Voice.LogEnabled)
                Debug.Log("[NAV] " + NavText.PointOfNoReturn);
        }

        /// <summary>ADR 0307: next limited stretch ahead. On the route every frame (a loop over the route's few
        /// restrictions); without a route the road ahead is scouted every <see cref="ScoutPeriodS"/>. No allocation.</summary>
        void UpdateRestriction(float dt)
        {
            if (m_Graph == null || !HasPosition) { m_Restr = default; return; }
            bool route = m_Guide.HasRoute && m_Guide.OnRoute && !m_Guide.Arrived;
            bool was = m_Restr.Active;
            if (route)
            {
                m_Restr.Active = RestrictionScout.OnRoute(Path, m_Guide.RouteS, RestrictionScout.WarnM, out m_Restr.R, out m_Restr.DistM);
                m_Restr.OnRoute = true;
            }
            else
            {
                m_ScoutT -= dt;
                if (m_ScoutT > 0f && !m_Restr.OnRoute) return;
                m_ScoutT = ScoutPeriodS;
                Truck = CurrentTruckLimits();
                m_Restr.Active = RestrictionScout.OnRoad(m_Graph, Position, HeadingDeg, Truck, RestrictionScout.WarnM, out m_Restr.R, out m_Restr.DistM);
                m_Restr.OnRoute = false;
                if (m_Restr.Active && m_Trip != null) m_Restr.R.Name = m_Trip.MapCurrentName(m_Restr.R.Name);
            }
            if (m_Restr.Active && !was)
            {
                RestrictionWarnings++;
                m_RestrOnLogged = false;
                LogRestriction("restriction ahead");
            }
            if (m_Restr.Active && m_Restr.DistM <= 0f && !m_RestrOnLogged) { m_RestrOnLogged = true; LogRestriction("on the restricted stretch"); }
        }

        void LogRestriction(string what)
        {
            var r = m_Restr.R;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[NAV] {0}: maxheight {1:F2} m, maxweight {2:F2} t, maxaxleload {3:F2} t, maxlength {4:F2} m (0 = none); combination {5:F2} m / {6:F2} t; exceeded={7}; in {8:F0} m on '{9}' ({10}); warning only, not blocked",
                what, r.MaxHeightCm / 100f, r.MaxWeightC / 100f, r.MaxAxleLoadC / 100f, r.MaxLengthCm / 100f,
                Truck.HeightCm / 100f, Truck.WeightCt / 100f, r.Exceeded, m_Restr.DistM, NameOf(r.Name), m_Restr.OnRoute ? "route" : "road ahead"));
        }

        /// <summary>For tests: one restriction update now (as Update does), scouting the road at once.</summary>
        public void UpdateRestrictionForTest() { m_ScoutT = 0f; UpdateRestriction(1f); }

        void Sample(float dt)
        {
            if (truck == null) { if (!m_TestPose) HasPosition = false; return; }
            HasPosition = true;
            Vector3 p = regionFrame != null ? regionFrame.InverseTransformPoint(truck.position) : truck.position;
            Vector3 f = regionFrame != null ? regionFrame.InverseTransformDirection(truck.forward) : truck.forward;
            Position = new Vector2(p.x, p.z);
            HeadingDeg = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            float v = truckBody != null ? Vector3.Dot(truckBody.linearVelocity, truck.forward) : 0f;
            SpeedMs = dt > 0f ? Mathf.Lerp(SpeedMs, v, 1f - Mathf.Exp(-dt / 0.3f)) : v;
        }

        /// <summary>For tests (ADR 0300): one position sample from the truck transform now.</summary>
        public void SampleForTest() => Sample(0f);

        /// <summary>For tests: replace the routing graph (e.g. a synthetic one with reachability flags, M27).</summary>
        public void SetGraphForTest(RouteGraph g)
        {
            m_Work.Cancel();
            m_Graph = g;
            m_NoReturn = default;
            m_Planner = new RoutePlanner(g);
            m_Path = RoutePath.For(g);
            m_Tracker.Reset();
        }

        /// <summary>For tests and captures: place the truck without a transform.</summary>
        public void SetPoseForTest(Vector2 pos, float headingDeg, float speedMs)
        {
            truck = null; m_TestPose = true; HasPosition = true; Position = pos; HeadingDeg = headingDeg; SpeedMs = speedMs;
            m_Tracker.Update(Path, Position, HeadingDeg, SpeedMs, 0.02f, ref m_Guide);
            int e = m_Graph.Snap(Position, 30f, out _, out _, out _);
            m_Street = e >= 0 ? m_Graph.EdgeName[e] : (ushort)0;
        }

        /// <summary>Tracking step with an explicit pose (tests: zero-GC loop without a scene).</summary>
        public void StepForTest(Vector2 pos, float headingDeg, float speedMs, float dt)
        {
            HasPosition = true; Position = pos; HeadingDeg = headingDeg; SpeedMs = speedMs;
            m_Tracker.Update(Path, Position, HeadingDeg, SpeedMs, dt, ref m_Guide);
        }

        // ------------------------------------------------------------------ destination and route

        /// <summary>Sets the destination pin (region metres); returns false when no road is within reach.
        /// M27: a tap in an off-reach part of the map (outside the main strongly connected component, ADR 0150) snaps
        /// the pin to the nearest node of the main component and reports <see cref="PlanStatus.GoalOffReach"/> -
        /// a clear message instead of a later "Brak dojazdu".</summary>
        public bool SetPin(Vector2 p)
        {
            if (m_Graph == null) return false;
            int any = m_Graph.Snap(p, RoutePlanner.SnapGoalM, out _, out _, out _);
            if (any >= 0 && m_Graph.EdgeNotDestination(any))   // M27 off-reach or ADR 0168 no-return zone
            {
                // Integration r5: a reachable road within the snap radius beats the nearest reachable node.
                int me = m_Graph.Snap(p, RoutePlanner.SnapGoalM, out _, out Vector2 mOn, out _, mainComponentOnly: true);
                if (me >= 0)
                {
                    return AcceptPin(p, mOn, m_Graph.EdgeName[me], PlanStatus.GoalOffReach);
                }
                int n = m_Graph.NearestMainNode(p);
                if (n < 0) { LastStatus = PlanStatus.GoalOffRoad; return false; }
                return AcceptPin(p, m_Graph.NodePos[n], m_Graph.MainNameAt(n), PlanStatus.GoalOffReach);
            }
            int e = m_Graph.Snap(p, RoutePlanner.SnapGoalM, out _, out Vector2 on, out _, mainComponentOnly: true);
            if (e < 0) { LastStatus = PlanStatus.GoalOffRoad; return false; }
            return AcceptPin(p, on, m_Graph.EdgeName[e], PlanStatus.Ok);
        }

        bool AcceptPin(Vector2 pin, Vector2 onRoad, ushort name, PlanStatus status)
        {
            m_Work.Cancel();
            TripNotice = null;
            if (m_Trip != null) EndTrip(false);   // a pin from the map replaces the trip (ADR 0302)
            if (m_Path != null && m_Path.HasRoute && PinOnRoad != onRoad)
            {
                m_Path.Clear();
                m_Tracker.Reset();
                m_Guide = default;
                m_Guide.Next = m_Guide.Then = -1;
                m_Restr = default;
                m_ScoutT = 0f;
            }
            HasPin = true; Pin = pin; PinOnRoad = onRoad; PinName = name;
            LastStatus = status;
            return true;
        }

        public PlanStatus PlanToPin()
        {
            if (m_Trip != null) return LastStatus;   // ADR 0302: the trip plans itself (incrementally)
            if (!HasPin || m_Graph == null) return LastStatus = PlanStatus.GoalOffRoad;
            m_Work.Cancel();
            Replan(false);
            if (LastStatus == PlanStatus.Ok) SaveDestination(Pin);
            return LastStatus;
        }

        void Replan(bool automatic)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            // Plan to the snapped point (M27: a pin redirected to the main component plans to that node, not to the off-reach tap).
            m_Planner.Truck = Truck;
            LastStatus = m_Planner.Plan(Position, HasPosition ? HeadingDeg : float.NaN, PinOnRoad, m_Path);
            LastPlanMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            if (automatic) { LastRerouteTime = Time.unscaledTime; RerouteCount++; }
            m_Tracker.Update(m_Path, Position, HeadingDeg, SpeedMs, 0f, ref m_Guide);
            if (!automatic || RerouteCount < 20)   // log, but not unbounded while circling off-route
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "[NAV] plan{0} status={1} length={2:F0} m edges={3} manoeuvres={4} expanded={5} {6:F2} ms",
                    automatic ? " (reroute)" : "", LastStatus, m_Path.Length, m_Path.DirectedCount, m_Path.ManCount, m_Planner.LastExpanded, LastPlanMs));
        }

        /// <summary>Removes the route and the pin (and the saved destination).</summary>
        public void ClearRoute()
        {
            if (m_Trip != null) EndTrip(true);
            m_Work.Cancel();
            TripNotice = null;
            HasPin = false;
            m_Path?.Clear();
            m_Tracker.Reset();
            m_Guide = default;
            m_Guide.Next = -1;
            LastStatus = PlanStatus.Ok;
            PlayerPrefs.DeleteKey(PrefPrefix + regionId);
        }

        void SaveDestination(Vector2 p)
        {
            PlayerPrefs.SetString(PrefPrefix + regionId, p.x.ToString("R", CultureInfo.InvariantCulture) + ";" + p.y.ToString("R", CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        bool TryLoadDestination(out Vector2 p)
        {
            p = default;
            string s = PlayerPrefs.GetString(PrefPrefix + regionId, "");
            int k = s.IndexOf(';');
            if (k <= 0) return false;
            if (!float.TryParse(s.Substring(0, k), NumberStyles.Float, CultureInfo.InvariantCulture, out float x)) return false;
            if (!float.TryParse(s.Substring(k + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out float y)) return false;
            if (float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(y) || float.IsInfinity(y)) return false;
            p = new Vector2(x, y);
            return true;
        }

        public string NameOf(ushort i) => m_Trip != null ? m_Trip.NameOf(i)
            : m_Graph != null && i < m_Graph.Names.Length ? m_Graph.Names[i] : "";

        // ------------------------------------------------------------------ multi-tile trip (ADR 0302)

        /// <summary>
        /// Starts a trip over several streamed tiles. <paramref name="frameX"/> / <paramref name="frameY"/> = EPSG:2180
        /// origin of the current region frame. The legs are planned incrementally, one per frame (<see cref="Update"/>,
        /// or <see cref="StepTripForTest"/>); the truck's leg first, so the guidance starts at once.
        /// </summary>
        public void StartTrip(NavTrip trip, double frameX, double frameY, bool remember = true)
        {
            if (trip == null) return;
            AnchorX = frameX; AnchorY = frameY;
            m_Trip = trip;
            m_Work.Cancel();
            TripNotice = null;
            Truck = CurrentTruckLimits();
            m_RestoreAt = -1f;
            m_Path?.Clear();
            trip.SetCurrent(regionId);
            // A failed reroute invalidates the current leg but leaves the planning cursor at the end.
            // Retrying a failed restore is safe after StepPlan ran, never after a constructor validation error.
            bool retry = trip.Strict && trip.Current >= 0 && trip.StepCount > 0 &&
                (trip.Failed || (trip.PlanDone && !trip.Legs[trip.Current].Planned));
            if (retry || (!trip.Failed && !trip.Truck.SameAs(Truck))) trip.ReplanRemaining(Truck);
            SetTripPin();
            m_TripPlanning = !trip.Failed;
            if (trip.Strict && trip.Failed)
            {
                InterruptCargo(NavText.CargoNoLegalRoute);
                return;
            }
            m_Tracker.Reset();
            m_Guide = default; m_Guide.Next = -1;
            if (remember) { PlayerPrefs.SetString(TripPref, trip.Id); PlayerPrefs.Save(); }
            Debug.Log($"[NAV] trip {trip.Id} ({trip.Label}): {trip.Legs.Length} tiles, current {regionId} = leg {trip.Current + 1}{(trip.Failed ? " FAILED " + trip.FailReason : "")}");
        }

        void SetTripPin()
        {
            HasPin = true;
            Pin = PinOnRoad = m_Trip.GoalIn(AnchorX, AnchorY);
            PinName = m_Trip.LabelName;
            LastStatus = m_Trip.Failed ? PlanStatus.NoPath : PlanStatus.Ok;
        }

        public TruckLimits CurrentTruckLimits()
        {
            var limits = Truck;
            if (WeightKgSource != null)
                limits.WeightCt = Mathf.Clamp((int)System.Math.Ceiling(WeightKgSource() / 10.0), 0, 65535);
            return limits;
        }

        /// <summary>Ends the trip (route and pin gone). <paramref name="forget"/>: also the remembered choice.</summary>
        public void EndTrip(bool forget)
        {
            if (m_Trip == null) return;
            Debug.Log($"[NAV] trip {m_Trip.Id} ended");
            forget &= !m_Trip.Strict;
            m_Work.Cancel();
            m_Trip = null; m_TripPlanning = false;
            HasPin = false;
            m_Tracker.Reset();
            m_Guide = default; m_Guide.Next = -1;
            if (forget) { PlayerPrefs.SetString(TripPref, "-"); PlayerPrefs.Save(); }
        }

        void InterruptCargo(string reason)
        {
            // Only a failed snap on the truck's own leg describes the vehicle's position.
            bool offRoad = reason == NavText.CargoNoLegalRoute && m_Trip != null && m_Trip.Current >= 0 &&
                !m_Trip.Legs[m_Trip.Current].Planned && m_Trip.Legs[m_Trip.Current].Status == PlanStatus.StartOffRoad;
            EndTrip(false);
            m_Restr = default;
            m_ScoutT = 0f;
            LastStatus = offRoad ? PlanStatus.StartOffRoad : PlanStatus.NoPath;
            TripNotice = offRoad ? NavText.StartOffRoad : reason;
        }

        bool RefreshTripLimits()
        {
            var t = m_Trip;
            if (t == null || t.Failed || t.Current < 0 || !HasPosition) return false;
            Truck = CurrentTruckLimits();
            if (t.Truck.SameAs(Truck)) return false;
            m_Work.Cancel();
            t.ReplanRemaining(Truck);
            m_TripPlanning = true;
            m_Tracker.Reset();
            m_Restr = default;
            m_ScoutT = 0f;
            return true;
        }

        void AdvanceTripPlan()
        {
            RefreshTripLimits();
            if (m_TripPlanning) StepTrip();
        }

        /// <summary>One incremental planning step (one leg); composes after the truck's leg and at the end.</summary>
        void StepTrip()
        {
            var t = m_Trip;
            // A fresh trip has no entry portal for leg zero. The truck position is local to its own tile.
            if (t.StepCount == 0 && t.Current < 0)
            {
                m_TripPlanning = false;
                if (t.Strict) InterruptCargo(NavText.CargoOffCorridor);
                else LastStatus = PlanStatus.NoPath;
                return;
            }
            int before = t.PlannedCount;
            bool done = t.StepPlan(Position, HasPosition ? HeadingDeg : float.NaN);
            int after = t.PlannedCount;
            if (t.Failed)
            {
                m_TripPlanning = false;
                LastStatus = PlanStatus.NoPath;
                Debug.LogWarning($"[NAV] trip {t.Id} planning failed: {t.FailReason}");
                if (t.Strict) { InterruptCargo(NavText.CargoNoLegalRoute); return; }
                // The end of a partial corridor is not a destination.
                t.Combined?.Clear();
                return;
            }
            if ((!t.Strict && before == 0 && after > 0) || done)
            {
                t.Compose(AnchorX, AnchorY);
                m_Tracker.Update(Path, Position, HeadingDeg, SpeedMs, 0f, ref m_Guide);
            }
            if (done)
            {
                m_TripPlanning = false;
                LastPlanMs = t.TotalPlanMs;
                var c = t.Combined;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[NAV] trip {0} planned: legs {1}..{2}, length {3:F0} m, ETA {4:F0} s, points {5}, manoeuvres {6}, planning {7:F1} ms over {8} frames (max leg {9:F2} ms), legs over a truck limit {10}",
                    t.Id, t.Current + 1, t.Legs.Length, c != null ? c.Length : 0f, m_Guide.RemainingSeconds,
                    c != null ? c.Count : 0, c != null ? c.ManCount : 0, t.TotalPlanMs, t.StepCount, t.MaxLegMs, t.RelaxedCount));
            }
        }

        /// <summary>Off the route during a trip: re-plan the truck's leg only (one A* in this tile, no allocation) and
        /// recompose. Off the corridor (tile not on the trip) there is nothing to plan in: the route stays drawn.</summary>
        void BeginReroute()
        {
            var trip = m_Trip;
            m_WorkLeg = trip?.Current ?? -1;
            if (trip != null && (m_WorkLeg < 0 || m_TripPlanning || RefreshTripLimits())) return;
            var leg = trip?.Legs[m_WorkLeg];
            bool last = trip == null || m_WorkLeg == trip.Legs.Length - 1;
            bool strict = trip != null && trip.Strict;
            long revision = m_Work.Begin(Position, HasPosition ? HeadingDeg : float.NaN,
                leg == null ? PinOnRoad : leg.Exit, Truck, trip != null, strict, last,
                strict && !last ? leg.ExitPortal : (Vector2?)null);
            if (m_Work.Supply(revision, m_Work.PageRead, leg == null ? m_Graph : leg.Graph,
                leg == null ? m_Planner : leg.Planner) && !m_Work.Pending)
                FinishReroute(leg);
        }

        void AdvanceReroute()
        {
            if (!m_Work.Pending) return;
            var leg = m_Trip?.Legs[m_WorkLeg];
            if (m_Work.Tick(m_Work.Revision, m_Work.PageRead, leg == null ? m_Path : leg.Path))
                FinishReroute(leg);
        }

        void FinishReroute(NavTrip.Leg leg)
        {
            LastPlanMs = m_Work.WorkMs;
            RerouteCount++;
            LastStatus = m_Work.Status;
            LastRerouteTime = LastStatus == PlanStatus.Ok ? Time.unscaledTime : -100f;
            if (leg != null)
            {
                if (LastStatus == PlanStatus.AlreadyThere)
                {
                    leg.Path.Clear();
                    LastStatus = PlanStatus.Ok;
                }
                if (m_Trip.Strict && LastStatus == PlanStatus.Ok && m_WorkLeg + 1 < m_Trip.Legs.Length)
                {
                    var next = m_Trip.Legs[m_WorkLeg + 1];
                    if (next.Planned && !Joins(leg, next)) LastStatus = PlanStatus.NoPath;
                }
                leg.Status = LastStatus;
                leg.Planned = LastStatus == PlanStatus.Ok;
                leg.PlanMs = LastPlanMs;
                leg.Relaxed = m_Work.Relaxed;
                if (!leg.Planned && m_Trip.Strict) { InterruptCargo(NavText.CargoNoLegalRoute); return; }
                if (leg.Planned) m_Trip.Compose(AnchorX, AnchorY);
            }
            m_Tracker.Update(Path, Position, HeadingDeg, SpeedMs, 0f, ref m_Guide);
        }

        static bool Joins(NavTrip.Leg from, NavTrip.Leg to)
        {
            if (from.Path.DirectedCount == 0 || to.Path.DirectedCount == 0 ||
                from.Path.Count == 0 || to.Path.Count == 0) return false;
            int a = from.Path.Directed[from.Path.DirectedCount - 1], b = to.Path.Directed[0];
            var ga = from.Graph; var gb = to.Graph;
            return SameCut(ga.NodePos[ga.EndNode(a)], gb.NodePos[gb.StartNode(b)], from, to) &&
                SameCut(from.Path.Points[from.Path.Count - 1], to.Path.Points[0], from, to) &&
                Vector2.Dot(ga.DirectionAt(a, ga.GeomLength(a >> 1), 1f), gb.DirectionAt(b, 0f, 1f)) > 0.5f;
        }

        static bool SameCut(Vector2 end, Vector2 start, NavTrip.Leg from, NavTrip.Leg to)
        {
            // Same cut through the road, allowing float coordinates in different tile frames (WORKING_VALUE).
            const double toleranceM = 0.05;
            double dx = (from.AnchorX - to.AnchorX) + end.x - start.x;
            double dy = (from.AnchorY - to.AnchorY) + end.y - start.y;
            return dx * dx + dy * dy <= toleranceM * toleranceM;
        }

        void ReplanTripLeg()
        {
            var t = m_Trip;
            if (t.Current < 0 || m_TripPlanning) return;
            if (RefreshTripLimits()) return;
            if (!t.PlanLeg(t.Current, Position, HeadingDeg) && t.Strict)
            {
                InterruptCargo(NavText.CargoNoLegalRoute);
                return;
            }
            LastPlanMs = t.Legs[t.Current].PlanMs;
            LastRerouteTime = Time.unscaledTime; RerouteCount++;
            if (t.Legs[t.Current].Planned) t.Compose(AnchorX, AnchorY);
            LastStatus = t.Legs[t.Current].Status;
            m_Tracker.Update(Path, Position, HeadingDeg, SpeedMs, 0f, ref m_Guide);
            if (RerouteCount < 20)
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "[NAV] trip reroute in {0}: status={1} remaining={2:F0} m {3:F2} ms",
                    regionId, LastStatus, m_Guide.RemainingM, LastPlanMs));
        }

        /// <summary>For tests: run the incremental trip planning to the end (one leg per call, as Update does).</summary>
        public int StepTripForTest(int maxSteps = 1000)
        {
            int n = 0;
            RefreshTripLimits();
            while (m_TripPlanning && n < maxSteps) { StepTrip(); n++; }
            m_Tracker.Update(Path, Position, HeadingDeg, SpeedMs, 0f, ref m_Guide);
            return n;
        }

        /// <summary>For tests: the re-route path of a trip (as Update does after leaving the route).</summary>
        public void ReplanTripLegForTest() => ReplanTripLeg();
    }
}
