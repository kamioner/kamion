using System.Collections.Generic;
using Game.Core.Navigation;
using Game.UI.CabDisplays;
using Game.UI.Navigation;
using Game.Vehicle.Runtime;
using Game.World;
using Game.World.Streaming;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// ADR 0300: keeps the GPS (<see cref="NavigationService"/>: HUD minimap, full map) and the cab navigation screen on
    /// the streamed tile under the truck. Before it the GPS stayed on the start region: after the first origin rebase
    /// the truck was measured in the start region's frame, and once that region was unloaded (its root destroyed) in the
    /// world frame - the minimap showed the start region's streets around a wrong point and nothing under the truck
    /// (owner's run Bialystok -> Tykocin, s24).
    /// - Switch: when the truck is <see cref="switchInsideM"/> inside another tile (hysteresis at the seam), or at once
    ///   when the region the GPS measures in lost its frame. Frame = the tile's region root
    ///   (<see cref="WorldStreamer.FrameOf"/>), which every origin rebase moves together with the truck - no offset.
    /// - Neighbours: every other Ready tile with a map is drawn around the current one, moved by its origin difference.
    /// Checks every <see cref="intervalS"/>; allocation only on a switch / a change of the resident set (tile events).
    /// No streaming (single region, DrivingLab) = does nothing.
    /// ADR 0302: also starts the multi-tile GPS trip (<see cref="NavTrip"/>, Resources/Nav/nav_trips.json) once the GPS
    /// stands in a tile: destination = <c>-route_to</c> when given, else the one chosen last in the map (PlayerPrefs
    /// <see cref="NavigationService.TripPref"/>), else <see cref="WorldStreamer.routeDestination"/> (default tykocin).
    /// The map UI's destination button goes through <see cref="NavigationService.RequestTrip"/> to <see cref="StartTrip"/>.
    /// </summary>
    public sealed class NavStreamFollower : MonoBehaviour
    {
        public NavigationService nav;
        public CabScreens screens;
        public Transform vehicle;
        [Tooltip("Seconds between checks")] public float intervalS = 0.25f;
        [Tooltip("Metres the truck must be inside the next tile before the GPS switches to it (seam hysteresis, WORKING_VALUE)")]
        public float switchInsideM = 15f;

        float m_T;
        bool[] m_Drawn;            // Ready neighbour set drawn now (index = tile)
        readonly Dictionary<string, NavMapData> m_Maps = new Dictionary<string, NavMapData>();
        readonly List<NavMapData> m_Shifted = new List<NavMapData>();

        public int SwitchCount { get; private set; }
        /// <summary>ADR 0302: start the multi-tile trip automatically (tests switch it off).</summary>
        public bool autoTrip = true;
        bool m_TripTried;
        float m_LogT = -1f;
        bool m_ArrivedLogged;
        /// <summary>ADR 0302 evidence: launch argument <c>-nav_log &lt;s&gt;</c> logs the GPS state every s seconds
        /// ([NAV] status: tile, leg, remaining, ETA, on route) - allocates a log line, so only when asked.</summary>
        public float logEveryS = -1f;
        NavTripsData m_Trips;
        NavTripsData m_Jobs;
        IEnumerator<NavTrip> m_OfferSearch;
        readonly Dictionary<string, NavTrip> m_OfferPlans = new Dictionary<string, NavTrip>();
        readonly List<string> m_ChoiceIds = new List<string>(), m_ChoiceLabels = new List<string>();
        NavOfferPose m_OfferStart;
        TileData m_OfferTile;
        List<NavTripData> m_AvailableOffers;
        public string CurrentTile => nav != null ? nav.regionId : "";

        public static NavStreamFollower Install(GameObject host, NavigationService nav, CabScreens screens, Transform vehicle)
        {
            if (host == null || nav == null) return null;
            if (!host.TryGetComponent(out NavStreamFollower f)) f = host.AddComponent<NavStreamFollower>();
            f.nav = nav; f.screens = screens; f.vehicle = vehicle;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-nav_log" && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s) && s > 0f)
                    f.logEveryS = s;
            return f;
        }

        void Update()
        {
            StepChoices();
            m_T -= Time.unscaledDeltaTime;
            if (m_T > 0f) return;
            m_T = intervalS;
            var ws = WorldStreamer.Active;
            if (ws != null && ws.Graph != null && nav != null && vehicle != null) Step(ws);
            if (logEveryS > 0f && nav != null && !m_ArrivedLogged && nav.Guidance.Arrived && nav.Trip != null && nav.Trip.Current + 1 == nav.Trip.Legs.Length)
            {
                // ADR 0345: one line when the last leg reports "Cel osiągnięty" (scripts/record-drive.ps1 stops the recording on it)
                m_ArrivedLogged = true;
                Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture, "[NAV] arrived t={0:F1}s tile={1} trip={2} text='{3}'",
                    Time.unscaledTime, nav.regionId, nav.Trip.Id, NavText.Arrived));
            }
            if (logEveryS > 0f && nav != null && Time.unscaledTime >= m_LogT)
            {
                m_LogT = Time.unscaledTime + logEveryS;
                var gd = nav.Guidance;
                var t = nav.Trip;
                Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "[NAV] status t={0:F0}s tile={1} trip={2} leg={3}/{4} route={5} onRoute={6} remaining={7:F0} m eta={8:F0} s next={9:F0} m street='{10}' pos=({11:F1},{12:F1}) pathV={13}",
                    Time.unscaledTime, nav.regionId, t != null ? t.Id : "-", t != null ? t.Current + 1 : 0, t != null ? t.Legs.Length : 0,
                    gd.HasRoute, gd.OnRoute, gd.RemainingM, gd.RemainingSeconds, gd.Next >= 0 ? gd.NextM : -1f, nav.NameOf(nav.CurrentStreet),
                    nav.Position.x, nav.Position.y, nav.Path != null ? nav.Path.Version : -1));
            }
        }

        /// <summary>One check (public for tests).</summary>
        public void Step(WorldStreamer ws)
        {
            var g = ws.Graph;
            Vector3 p = vehicle.position;
            double x = ws.AnchorX + p.x, y = ws.AnchorY + p.z;
            int cur = g.TileAt(x, y);
            int navTile = g.IndexOf(nav.regionId);
            bool lost = nav.regionFrame == null;
            if (cur >= 0 && cur != navTile && ws.FrameOf(cur) != null &&
                (lost || navTile < 0 || InsideM(g.Tiles[cur], x, y) >= switchInsideM))
            {
                if (Switch(ws, navTile, cur)) navTile = cur;
            }
            else if (lost && navTile >= 0)
            {
                var fr = ws.FrameOf(navTile);
                if (fr != null) { nav.regionFrame = fr; if (screens != null) screens.regionFrame = fr; }
            }
            if (navTile >= 0) UpdateNeighbours(ws, navTile);
            if (!m_TripTried && autoTrip && navTile >= 0 && nav.HasPosition) { m_TripTried = true; AutoStartTrip(ws); }
        }

        // ------------------------------------------------------------------ multi-tile trip (ADR 0302)

        NavTripsData Trips() => m_Trips ??= NavTripsData.LoadDefault();

        void AutoStartTrip(WorldStreamer ws)
        {
            var trips = Trips();
            var jobs = Resources.Load<TextAsset>("Nav/cargo_trips.authored");
            if (jobs != null) m_Jobs = JsonUtility.FromJson<NavTripsData>(jobs.text);
            nav.RefreshTripChoices = () => RefreshChoices(ws);
            nav.StopTripChoiceRefresh = StopChoices;
            SetOrdinaryChoices();
            nav.RequestTrip = id =>
            {
                if (string.IsNullOrEmpty(id)) { nav.EndTrip(true); return; }
                var w = WorldStreamer.Active;
                if (w != null && StartTrip(w, id)) w.routeDestination = id;   // the route autopilot follows the choice too
            };
            string id = ChooseTrip(System.Environment.GetCommandLineArgs(), PlayerPrefs.GetString(NavigationService.TripPref, ""), ws.routeDestination, trips);
            if (id == null) { Debug.Log("[NAV] trip: none chosen"); return; }
            if (StartTrip(ws, id)) ws.routeDestination = id;
        }

        void SetOrdinaryChoices()
        {
            m_ChoiceIds.Clear();
            m_ChoiceLabels.Clear();
            foreach (var t in Trips().trips) { m_ChoiceIds.Add(t.id); m_ChoiceLabels.Add(t.label); }
            PublishChoices();
        }

        void PublishChoices()
        {
            nav.TripIds = m_ChoiceIds.ToArray();
            nav.TripLabels = m_ChoiceLabels.ToArray();
        }

        void RefreshChoices(WorldStreamer ws)
        {
            StopChoices();
            SetOrdinaryChoices();
            if (m_Jobs?.trips == null || !nav.HasPosition) return;
            var trailer = CoupledTrailer();
            int tile = ws.Graph.IndexOf(nav.regionId);
            if (trailer == null || tile < 0) return;
            var offers = m_Jobs.AvailableOffers(nav.regionId, trailer.Preset.ToString(), id => TileInBuild(ws, id));
            if (offers.Count == 0) return;

            m_AvailableOffers = offers;
            m_OfferTile = ws.Graph.Tiles[tile];
            m_OfferStart = CaptureOfferPose(trailer);
            m_OfferSearch = NavTrip.PlanOffers(offers, job => CreateJob(ws, job), m_OfferStart.Position, m_OfferStart.Heading).GetEnumerator();
            nav.TripChoicesPlanning = true;
        }

        TrailerBody CoupledTrailer() => vehicle != null && vehicle.TryGetComponent<VehicleBody>(out var body) && body.Coupled
            ? body.Trailer : null;

        NavOfferPose CaptureOfferPose(TrailerBody trailer) => new NavOfferPose(nav.regionId, nav.Position, nav.HeadingDeg,
            nav.CurrentTruckLimits(), trailer.GetInstanceID(), (int)trailer.Preset);

        void StepChoices()
        {
            if (m_OfferTile == null) return;
            var trailer = CoupledTrailer();
            if (!nav.HasPosition || trailer == null || !m_OfferStart.KeepsSearch(CaptureOfferPose(trailer)) ||
                !NavTripsData.SamePickupAvailability(m_AvailableOffers, m_OfferTile.anchorX, m_OfferTile.anchorY,
                    m_OfferStart.Position, nav.Position))
            {
                StopChoices();
                SetOrdinaryChoices();
                return;
            }
            if (m_OfferSearch == null) return;
            if (!m_OfferSearch.MoveNext())
            {
                m_OfferSearch.Dispose();
                m_OfferSearch = null;
                nav.TripChoicesPlanning = false;
                return;
            }
            var trip = m_OfferSearch.Current;
            if (trip == null) return;
            m_OfferPlans.Add(trip.Id, trip);
            m_ChoiceIds.Add(trip.Id);
            m_ChoiceLabels.Add(trip.Label);
            PublishChoices();
        }

        void StopChoices()
        {
            m_OfferSearch?.Dispose();
            m_OfferSearch = null;
            m_OfferTile = null;
            m_AvailableOffers = null;
            m_OfferPlans.Clear();
            nav.TripChoicesPlanning = false;
        }

        static bool TileInBuild(WorldStreamer ws, string id) =>
            Application.CanStreamedLevelBeLoaded(RegionScenes.TileSceneNameFor(id, ws.contentTier));

        bool CanStartJob(WorldStreamer ws, NavTripData job)
        {
            if (!nav.HasPosition || !m_Jobs.DeliveryAvailable(job, nav.regionId, id => TileInBuild(ws, id))) return false;
            var trailer = CoupledTrailer();
            if (trailer == null || trailer.Preset.ToString() != job.cargoPreset) return false;
            int current = ws.Graph.IndexOf(nav.regionId);
            if (current < 0) return false;
            var tile = ws.Graph.Tiles[current];
            return job.IsWithinPickup(tile.anchorX, tile.anchorY, nav.Position);
        }

        NavTrip CreateJob(WorldStreamer ws, NavTripData job)
        {
            if (!CanStartJob(ws, job)) return null;
            var trip = CreateTrip(ws, job, true);
            trip.SetCurrent(nav.regionId);
            trip.Truck = nav.CurrentTruckLimits();
            return trip;
        }

        /// <summary>Trip id to start: <c>-route_to</c> / <c>route_to=</c> given, else the remembered choice ("-" = none →
        /// null), else <paramref name="streamerDestination"/>. An obsolete trip id is treated as an absent preference.</summary>
        public static string ChooseTrip(string[] args, string remembered, string streamerDestination, NavTripsData trips)
        {
            if (args != null)
                foreach (var a in args)
                    if (a == "-route_to" || a == "--route_to" || a.StartsWith("route_to=", System.StringComparison.Ordinal))
                        return RouteLinks.DestinationFromArgs(args);
            if (remembered == "-") return null;
            if (!string.IsNullOrEmpty(remembered) && trips.Find(remembered) != null) return remembered;
            return string.IsNullOrEmpty(streamerDestination) ? RouteLinks.DefaultDestination : streamerDestination;
        }

        /// <summary>Starts trip <paramref name="id"/> from the GPS's current tile (allocates: a planning event).</summary>
        public bool StartTrip(WorldStreamer ws, string id)
        {
            var job = m_Jobs?.Find(id);
            var data = job ?? Trips().Find(id);
            var g = ws.Graph;
            int cur = g.IndexOf(nav.regionId);
            if (data == null || cur < 0) { Debug.LogWarning($"[NAV] trip '{id}' not started ({(data == null ? "unknown trip" : "GPS tile not in the tile graph")})"); return false; }
            NavTrip trip;
            if (job == null) trip = CreateTrip(ws, data, false);
            else
            {
                var trailer = CoupledTrailer();
                if (m_OfferPlans.TryGetValue(job.id, out trip) && nav.HasPosition && trailer != null &&
                    m_OfferStart.CanReusePlan(CaptureOfferPose(trailer)) && CanStartJob(ws, job))
                    m_OfferPlans.Remove(job.id); // The active trip now owns its mutable paths and planning buffers.
                else
                    trip = CreateJob(ws, job);
                if (trip == null || trip.Failed) return false;
            }
            nav.StartTrip(trip, g.Tiles[cur].anchorX, g.Tiles[cur].anchorY, remember: job == null);
            return true;
        }

        static NavTrip CreateTrip(WorldStreamer ws, NavTripData data, bool strict)
        {
            var g = ws.Graph;
            return new NavTrip(data, tid =>
            {
                int i = g.IndexOf(tid);
                return i >= 0 ? (true, g.Tiles[i].anchorX, g.Tiles[i].anchorY) : (false, 0.0, 0.0);
            }, strict);
        }

        /// <summary>Distance [m] of (x, y) inside the tile rectangle (negative = outside).</summary>
        public static double InsideM(TileData t, double x, double y) =>
            System.Math.Min(System.Math.Min(x - t.xmin, t.xmax - x), System.Math.Min(y - t.ymin, t.ymax - y));

        bool Switch(WorldStreamer ws, int from, int to)
        {
            var g = ws.Graph;
            var tt = g.Tiles[to];
            var frame = ws.FrameOf(to);
            Vector2 oldToNew = from >= 0
                ? new Vector2((float)(g.Tiles[from].anchorX - tt.anchorX), (float)(g.Tiles[from].anchorY - tt.anchorY))
                : Vector2.zero;
            if (!nav.SwitchRegion(tt.id, frame, oldToNew)) return false;
            SwitchCount++;
            if (screens != null)
            {
                screens.regionFrame = frame;
                screens.regionId = tt.id;
                screens.NavLayout.Map = MapOf(tt.id);
            }
            m_Drawn = null;   // rebuild the neighbour set in the new frame
            return true;
        }

        NavMapData MapOf(string id)
        {
            if (!m_Maps.TryGetValue(id, out var m)) { m = NavMapData.Load(id); m_Maps[id] = m; }
            return m;
        }

        void UpdateNeighbours(WorldStreamer ws, int cur)
        {
            var g = ws.Graph;
            if (m_Drawn == null || m_Drawn.Length != g.Count) { m_Drawn = new bool[g.Count]; Rebuild(ws, cur); return; }
            for (int i = 0; i < g.Count; i++)
            {
                bool want = i != cur && ws.FrameOf(i) != null;
                if (want != m_Drawn[i]) { Rebuild(ws, cur); return; }
            }
        }

        void Rebuild(WorldStreamer ws, int cur)
        {
            var g = ws.Graph;
            var c = g.Tiles[cur];
            m_Shifted.Clear();
            for (int i = 0; i < g.Count; i++)
            {
                m_Drawn[i] = i != cur && ws.FrameOf(i) != null;
                if (!m_Drawn[i]) continue;
                var m = MapOf(g.Tiles[i].id);
                if (m == null) continue;
                m_Shifted.Add(m.Shifted(new Vector2((float)(g.Tiles[i].anchorX - c.anchorX), (float)(g.Tiles[i].anchorY - c.anchorY))));
            }
            nav.SetNeighbourMaps(m_Shifted);
        }
    }
}
