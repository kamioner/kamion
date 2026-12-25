using System;
using System.Collections.Generic;
using Game.Core.Navigation;
using UnityEngine;

namespace Game.UI.Navigation
{
    /// <summary>JsonUtility shape of Resources/Nav/nav_trips.json (tools/ui/build_nav_trips.py, ADR 0302).</summary>
    [Serializable]
    public sealed class NavTripsData : ISerializationCallbackReceiver
    {
        public string schema;
        public string[] requiredTiles;
        public CargoStage[] stages = Array.Empty<CargoStage>();
        public NavTripData[] trips = Array.Empty<NavTripData>();

        public const string ResourcePath = "Nav/nav_trips";

        public static NavTripsData LoadDefault()
        {
            var ta = Resources.Load<TextAsset>(ResourcePath);
            return ta != null ? JsonUtility.FromJson<NavTripsData>(ta.text) : new NavTripsData();
        }

        public void OnBeforeSerialize() { }

        // Both Resources catalogs go through JsonUtility. Keep Find and the offer scan
        // on the same ordered list, with no first-wins choice for ambiguous IDs.
        public void OnAfterDeserialize()
        {
            trips ??= Array.Empty<NavTripData>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var duplicates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var trip in trips)
                if (!string.IsNullOrWhiteSpace(trip?.id) && !seen.Add(trip.id))
                    duplicates.Add(trip.id);

            int count = 0;
            for (int i = 0; i < trips.Length; i++)
            {
                var trip = trips[i];
                string reason = string.IsNullOrWhiteSpace(trip?.id) ? "empty id" :
                    duplicates.Contains(trip.id) ? "duplicate id" : InvalidSide(trip);
                if (reason != null)
                {
                    Debug.LogWarning($"Nav trips[{i}] id='{trip?.id}': {reason}");
                    continue;
                }
                trips[count++] = trip;
            }
            if (count != trips.Length) Array.Resize(ref trips, count);
        }

        static string InvalidSide(NavTripData trip)
        {
            if (trip.joins != null)
                for (int i = 0; i < trip.joins.Length; i++)
                    if (NavTrip.SideDir(trip.joins[i]?.side) == Vector2.zero)
                        return $"unknown joins[{i}].side='{trip.joins[i]?.side}'";
            return null;
        }

        public NavTripData Find(string id)
        {
            if (trips != null)
                foreach (var t in trips)
                    if (t != null && string.Equals(t.id, id, StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }

        public bool DeliveryAvailable(NavTripData job, string region, Func<string, bool> tileInBuild)
        {
            if (job == null || string.IsNullOrWhiteSpace(job.id) || string.IsNullOrWhiteSpace(job.label) ||
                string.IsNullOrWhiteSpace(job.cargoPreset)) return false;
            var required = job.stage == 0 ? requiredTiles : Array.Find(stages ?? Array.Empty<CargoStage>(), s => s != null && s.id == job.stage)?.requiredTiles;
            return job.surveyAccepted && job.tiles != null && job.tiles.Length > 0 &&
                job.tiles[0] == region && job.goalTile == job.tiles[job.tiles.Length - 1] &&
                job.joins?.Length == job.tiles.Length - 1 && job.pickupRadiusM > 0 &&
                job.pickupX > 0 && job.pickupY > 0 && job.goalX > 0 && job.goalY > 0 &&
                required != null && required.Length > 0 &&
                Array.TrueForAll(required, id => !string.IsNullOrWhiteSpace(id) && tileInBuild(id)) &&
                Array.TrueForAll(job.tiles, id => !string.IsNullOrWhiteSpace(id) && tileInBuild(id));
        }

        public string QualifyOffers(Func<string, bool> built, bool positioned, string region,
            double x, double y, string preset, List<NavTripData> eligible, List<NavTripData> candidates = null)
        {
            eligible.Clear();
            candidates?.Clear();
            bool packaged = false, atPickup = false;
            foreach (var job in trips ?? Array.Empty<NavTripData>())
            {
                if (job?.tiles == null || job.tiles.Length == 0 || !DeliveryAvailable(job, job.tiles[0], built) ||
                    !job.ValidJoins() || !job.ValidDeliveryTerms()) continue;
                packaged = true;
                if (job.tiles[0] == region && CanLoadOfferPreset(preset, job.cargoPreset))
                    candidates?.Add(job);
                if (!positioned || !job.AtPickup(region, x, y)) continue;
                atPickup = true;
                if (CanLoadOfferPreset(preset, job.cargoPreset)) eligible.Add(job);
            }
            if (!packaged) return NavText.CargoAbsent;
            if (!positioned) return NavText.CargoWaiting;
            if (!atPickup) return NavText.CargoOutside;
            return eligible.Count == 0 ? NavText.CargoWrongRig : NavText.CargoOfferSearch;
        }

        /// <summary>Complete courses that start in <paramref name="region"/> and fit the trailer, wherever the truck is.</summary>
        public void OffersFrom(string region, string preset, Func<string, bool> built, List<NavTripData> result)
        {
            result.Clear();
            foreach (var job in trips ?? Array.Empty<NavTripData>())
                if (DeliveryAvailable(job, region, built) && job.ValidJoins() && job.ValidDeliveryTerms() &&
                    CanLoadOfferPreset(preset, job.cargoPreset)) result.Add(job);
        }

        /// <summary>Coupled standard trailers (Empty/Cargo24t/Gross40t) can be loaded/reloaded at pickup for loadable offers.</summary>
        public static bool SamePickupAvailability(List<NavTripData> candidates, string region,
            double startX, double startY, double x, double y)
        {
            foreach (var job in candidates)
                if (job.AtPickup(region, startX, startY) != job.AtPickup(region, x, y)) return false;
            return true;
        }

        public static bool CanLoadOfferPreset(string currentPreset, string requiredPreset) =>
            !string.IsNullOrEmpty(currentPreset) &&
            (currentPreset == requiredPreset ||
             ((requiredPreset == "Cargo24t" || requiredPreset == "Gross40t") &&
              (currentPreset == "Empty" || currentPreset == "Cargo24t" || currentPreset == "Gross40t")));
    }

    [Serializable]
    public sealed class CargoStage
    {
        public int id;
        public string[] requiredTiles;
    }

    [Serializable]
    public sealed class NavTripData
    {
        public string id, label, goalTile;
        public string cargoPreset;
        public int stage;
        public bool surveyAccepted;
        // Optional initial tractor rear axle in EPSG:2180, clockwise from grid north.
        public double startX, startY;
        public float startYawDeg;
        public double pickupX, pickupY, pickupRadiusM;

        // EPSG:2180 dock centre. Yaw from north towards east, pointing out into the yard.
        // The GPS goal may be on the access road. Zero yaw is a valid measured direction.
        public string companyId, gateId;
        public double dockX, dockY, dockWidthM, dockLengthM, dockYawRad;
        public bool dockYawMeasured;
        // Optional tractor pose at the start of actual0.csv (EPSG:2180, clockwise from north).
        public double reverseX, reverseY;
        public float reverseHeadingDeg;
        public int agreedGrosz, grossKg, maxGrossKg;
        public decimal AgreedPln => agreedGrosz / 100m;
        /// <summary>Only for a regular client (<see cref="CareerCatalog.RegularOffer"/>). Never stored in the catalogue.</summary>
        [NonSerialized] public bool regular;
        internal NavTripData Copy() => (NavTripData)MemberwiseClone();

        static bool Positive(double value) => value > 0 && !double.IsInfinity(value);

        // DeliveryAvailable checks scene coverage. Require settlement and manoeuvre
        // data at offer scan time for every delivery offer.
        internal bool ValidDeliveryTerms()
        {
            return (cargoPreset == "Cargo24t" || cargoPreset == "Gross40t") &&
                grossKg > 24000 && grossKg <= maxGrossKg &&
                agreedGrosz > 0 && !string.IsNullOrWhiteSpace(companyId) && !string.IsNullOrWhiteSpace(gateId) &&
                Positive(pickupX) && Positive(pickupY) && Positive(pickupRadiusM) &&
                Positive(goalX) && Positive(goalY) && Positive(dockX) && Positive(dockY) &&
                Positive(dockWidthM) && Positive(dockLengthM) && dockYawMeasured &&
                !double.IsNaN(dockYawRad) && !double.IsInfinity(dockYawRad);
        }

        internal bool ValidJoins()
        {
            for (int i = 0; i < joins.Length; i++)
                if (joins[i] == null || joins[i].from != tiles[i] || joins[i].to != tiles[i + 1] ||
                    NavTrip.SideDir(joins[i].side) == Vector2.zero ||
                    !Positive(joins[i].x) || !Positive(joins[i].y)) return false;
            return true;
        }

        public bool AtPickup(string region, double x, double y)
        {
            double dx = x - pickupX, dy = y - pickupY;
            return tiles[0] == region && dx * dx + dy * dy <= pickupRadiusM * pickupRadiusM;
        }
        public string[] tiles = Array.Empty<string>();
        public NavTripJoin[] joins = Array.Empty<NavTripJoin>();
        /// <summary>Goal, EPSG:2180 (end of the last tile's control route).</summary>
        public double goalX, goalY;
    }

    /// <summary>Seam crossing between tiles[i] and tiles[i+1] (EPSG:2180); side = side of the seam seen from "from".</summary>
    [Serializable]
    public sealed class NavTripJoin
    {
        public string from, to, side;
        public double x, y;
        // Optional outgoing road tangent at the cut, in the frame of the departing tile.
        public float exitEast, exitNorth;
    }

    /// <summary>
    /// ADR 0302: a GPS route over several streamed tiles. The routing graphs stay per tile (ADR 0150); the trip is a chain
    /// of legs, one per tile of the corridor (route_links.json, ADR 0285): leg i is planned in tile i's graph from the seam
    /// where the trip enters the tile (or from the truck in the current tile) to the seam where it leaves (or the goal).
    /// The legs are concatenated into ONE <see cref="RoutePath"/> in the frame of the current tile (each leg moved by its
    /// origin difference), so the tracker, the ETA, the minimap line and the cab screen work unchanged across seams.
    /// - Planning is incremental: <see cref="StepPlan"/> plans one leg per call (the service calls it once per frame).
    /// - Re-route after leaving the route: only the current leg (one A*, no allocation), then <see cref="Compose"/>.
    /// - Tile switch: <see cref="Compose"/> in the new frame - nothing re-planned, the goal is kept.
    /// - Street names: one table for the whole trip (strings de-duplicated), leg indices remapped at plan time.
    /// Compose allocates only when the combined path outgrows its capacity (tile / re-route event, never per frame).
    /// </summary>
    public sealed class NavTrip
    {
        /// <summary>Start / goal points of a leg are moved this far into the tile across the seam (both graphs end in the
        /// same boundary node there; inside the tile the snap is unambiguous). WORKING_VALUE.</summary>
        public const float SeamInsetM = 3f;
        internal const float ShortInsetM = 0.2f; // WORKING_VALUE: fallback for a junction close to the seam

        public sealed class Leg
        {
            public string RegionId;
            public double AnchorX, AnchorY;
            /// <summary>Entry / exit point in tile-local metres; HasEntry false for the first tile of the trip.</summary>
            public Vector2 Entry, Exit;
            public Vector2 EntryPortal, ExitPortal;
            public float EntryHeadingDeg;
            public bool HasEntry;
            public RouteGraph Graph;
            public RoutePlanner Planner;
            public RoutePath Path;
            public ushort[] NameMap;
            public PlanStatus Status = PlanStatus.NoPath;
            public bool Planned;
            /// <summary>Planned only with the truck limits relaxed (<see cref="RoutePlanner.RelaxTruckLimits"/>).</summary>
            public bool Relaxed;
            public double PlanMs;
        }

        public readonly string Id, Label;
        public readonly bool Strict;
        readonly int maxGrossKg;
        public readonly Leg[] Legs;
        readonly List<string> m_Names = new List<string> { "" };
        readonly Dictionary<string, ushort> m_NameIx = new Dictionary<string, ushort> { { "", 0 } };
        readonly ushort m_LabelName;
        int m_Next;            // next leg to plan (StepPlan)
        /// <summary>ADR 0307: the combination the restrictions on the trip are reported for (set before planning).</summary>
        public TruckLimits Truck = TruckLimits.Default;

        /// <summary>Leg of the tile the GPS measures in; -1 = the current tile is not on the trip.</summary>
        public int Current { get; private set; } = -1;
        public RoutePath Combined { get; private set; }
        public bool HasTimedHgv { get; private set; }

        // ADR 0164: directed edge ids are local to the graph. The flag carries no hours.
        internal static bool UsesTimedHgv(RouteGraph graph, RoutePath path)
        {
            for (int i = 0; i < path.DirectedCount; i++)
                if ((graph.EdgeFlags[path.Directed[i] >> 1] & RouteGraph.FlagHgvTimed) != 0) return true;
            return false;
        }
        public bool PlanDone => m_Next >= Legs.Length;
        public bool Failed { get; private set; }
        public string FailReason { get; private set; } = "";
        public double TotalPlanMs { get; private set; }
        public int ComposeCount { get; private set; }
        /// <summary>Calls of <see cref="StepPlan"/> that planned a leg (= frames of the incremental planning).</summary>
        public int StepCount { get; private set; }
        /// <summary>Trip street index of the trip label (destination name).</summary>
        public ushort LabelName => m_LabelName;
        /// <summary>Planned legs from the current one that needed the relaxed truck limits.</summary>
        public int RelaxedCount { get { int n = 0; for (int i = Mathf.Max(0, Current); i < Legs.Length; i++) if (Legs[i].Planned && Legs[i].Relaxed) n++; return n; } }
        public double MaxLegMs { get { double m = 0; foreach (var l in Legs) if (l.PlanMs > m) m = l.PlanMs; return m; } }
        public int PlannedCount { get { int n = 0; foreach (var l in Legs) if (l.Planned) n++; return n; } }

        /// <summary>Goal point in tile-local metres of the last leg.</summary>
        public Vector2 GoalLocal { get; }

        /// <summary>
        /// Builds the legs of <paramref name="data"/> (tile anchors from <paramref name="anchorOf"/>: tile id -> EPSG:2180
        /// origin; false = tile unknown → trip fails). Graphs load lazily in <see cref="StepPlan"/>.
        /// </summary>
        public NavTrip(NavTripData data, Func<string, (bool ok, double x, double y)> anchorOf, bool strict = false)
        {
            Strict = strict;
            maxGrossKg = data.maxGrossKg;
            Id = data.id; Label = string.IsNullOrEmpty(data.label) ? data.id : data.label;
            m_LabelName = Intern(Label);
            int n = data.tiles != null ? data.tiles.Length : 0;
            Legs = new Leg[n];
            for (int i = 0; i < n; i++)
            {
                var a = anchorOf(data.tiles[i]);
                var leg = new Leg { RegionId = data.tiles[i], AnchorX = a.x, AnchorY = a.y };
                if (!a.ok) { Failed = true; FailReason = "tile " + data.tiles[i] + " not in the tile graph"; }
                Legs[i] = leg;
            }
            for (int i = 0; i + 1 < n; i++)
            {
                var j = i < data.joins.Length ? data.joins[i] : null;
                if (j == null || j.from != data.tiles[i] || j.to != data.tiles[i + 1]) { Failed = true; FailReason = "join " + i + " does not match the tiles"; break; }
                Vector2 dir = SideDir(j.side);
                if (dir == Vector2.zero)
                {
                    Failed = true;
                    FailReason = $"id='{data.id}': unknown joins[{i}].side='{j.side}'";
                    break;
                }
                var a = Legs[i]; var b = Legs[i + 1];
                a.ExitPortal = new Vector2((float)(j.x - a.AnchorX), (float)(j.y - a.AnchorY));
                b.EntryPortal = new Vector2((float)(j.x - b.AnchorX), (float)(j.y - b.AnchorY));
                // At a fork the normal to the tile can snap to a neighbouring slip road.
                // Keep both portals fixed. Only inset the approach along the surveyed road.
                var approach = new Vector2(j.exitEast, j.exitNorth);
                if (approach == Vector2.zero) approach = dir;
                else if (!(Vector2.Dot(dir, approach) > 0) || float.IsInfinity(approach.sqrMagnitude))
                {
                    Failed = true;
                    FailReason = $"invalid exit direction at join {i}";
                    break;
                }
                a.Exit = a.ExitPortal - approach.normalized * SeamInsetM;
                b.Entry = b.EntryPortal + approach.normalized * SeamInsetM;
                b.EntryHeadingDeg = Mathf.Atan2(approach.x, approach.y) * Mathf.Rad2Deg;
                b.HasEntry = true;
            }
            if (n > 0)
            {
                var last = Legs[n - 1];
                GoalLocal = new Vector2((float)(data.goalX - last.AnchorX), (float)(data.goalY - last.AnchorY));
                last.Exit = GoalLocal;
            }
            else { Failed = true; FailReason = "no tiles"; }
        }

        /// <summary>Unit vector (east, north) across the seam, or zero for an unknown side.</summary>
        public static Vector2 SideDir(string side)
        {
            switch (side)
            {
                case "N": return new Vector2(0f, 1f);
                case "S": return new Vector2(0f, -1f);
                case "E": return new Vector2(1f, 0f);
                case "W": return new Vector2(-1f, 0f);
                default: return Vector2.zero;
            }
        }

        /// <summary>Each iteration spends at most one leg of planning and yields a completed offer, if any.</summary>
        public static IEnumerable<NavTrip> PlanOffers(IEnumerable<NavTripData> jobs,
            Func<NavTripData, NavTrip> create, Vector2 start, float heading)
        {
            foreach (var job in jobs)
            {
                var trip = create(job);
                if (trip == null || trip.Failed) continue;
                bool done;
                do
                {
                    done = trip.StepPlan(start, heading);
                    yield return done && !trip.Failed ? trip : null;
                } while (!done);
            }
        }

        public int IndexOf(string regionId) => IndexOf(regionId, 0);

        int IndexOf(string regionId, int start)
        {
            for (int i = start; i < Legs.Length; i++) if (Legs[i].RegionId == regionId) return i;
            return -1;
        }

        /// <summary>
        /// Prefers adjacent legs on direct transitions. If both neighbours match, use the closer seam
        /// in the new tile's frame, preferring forward progress when the distances tie or the position is unknown.
        /// With no adjacent match, search from the last known leg onward, including that leg after a detour.
        /// If all occurrences are earlier, use the first one, as when starting without progress.
        /// Off the corridor, keep the last known leg as the start of the displayed route.
        /// </summary>
        public void SetCurrent(string regionId, Vector2? positionInNewTile = null)
        {
            if (Current >= 0 && Legs[Current].RegionId == regionId) return;
            int previous = Current - 1;
            if (previous >= 0 && Legs[previous].RegionId == regionId)
            {
                int next = Current + 1;
                bool alsoNext = next < Legs.Length && Legs[next].RegionId == regionId;
                if (!alsoNext || (positionInNewTile is Vector2 position &&
                    (position - Legs[previous].ExitPortal).sqrMagnitude < (position - Legs[next].EntryPortal).sqrMagnitude))
                {
                    Current = m_From = previous;
                    return;
                }
            }

            Current = IndexOf(regionId, m_From);
            if (Current < 0) Current = IndexOf(regionId);
            if (Current >= 0) m_From = Current;
        }

        int m_From;   // first leg composed: the current one, or the last one the truck was on while off the corridor
        int m_ComposeCurrent = int.MinValue;
        int m_ComposeLegVer = -1;

        public void ReplanRemaining(TruckLimits limits)
        {
            Truck = limits;
            m_Next = m_From;
            for (int i = m_From; i < Legs.Length; i++) Legs[i].Planned = false;
            Combined?.Clear();
            HasTimedHgv = false;
            Failed = false;
            FailReason = "";
        }

        /// <summary>
        /// Plans the next unplanned leg (one A* in one tile; loads the tile's graph the first time - allocates, a planning
        /// event). The current leg is planned from <paramref name="pos"/> / <paramref name="headingDeg"/> (truck, current
        /// frame); legs before the current one are skipped. True when every leg is planned (or the trip failed).
        /// </summary>
        public bool StepPlan(Vector2 pos, float headingDeg)
        {
            if (Failed) return true;
            while (m_Next < Legs.Length && Current >= 0 && m_Next < Current) { Legs[m_Next].Planned = false; m_Next++; }
            if (m_Next >= Legs.Length) return true;
            int i = m_Next++;
            StepCount++;
            if (!PlanLeg(i, pos, headingDeg)) { Failed = true; FailReason = Legs[i].RegionId + ": " + Legs[i].Status; }
            return PlanDone || Failed;
        }

        /// <summary>Re-plans leg <paramref name="i"/> (the current one after leaving the route) from the truck. No
        /// allocation once the leg's graph is loaded.</summary>
        public bool PlanLeg(int i, Vector2 pos, float headingDeg)
        {
            var leg = Legs[i];
            if (Strict && maxGrossKg > 0 && (Truck.WeightCt <= 0 || Truck.WeightCt * 10L > maxGrossKg))
            {
                leg.Planned = false;
                leg.Status = PlanStatus.NoPath;
                return false;
            }
            if (leg.Planner == null)
            {
                leg.Graph ??= RouteGraph.Load(leg.RegionId);
                if (leg.Graph == null) { leg.Status = PlanStatus.NoPath; return false; }
                leg.Planner = new RoutePlanner(leg.Graph) { AllowTileExit = true, Truck = Truck };   // legs end on the seam (ADR 0302)
                leg.Path = RoutePath.For(leg.Graph);
                leg.NameMap = new ushort[leg.Graph.Names.Length];
                for (int k = 0; k < leg.NameMap.Length; k++) leg.NameMap[k] = Intern(leg.Graph.Names[k]);
            }
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            // the truck's leg starts at the truck; the others at their entry seam (the first tile of a trip started
            // elsewhere has no entry: from the truck too - the plan fails cleanly when the truck is not in that tile)
            bool fromTruck = i == Current || !leg.HasEntry;
            Vector2 start = fromTruck ? pos : leg.Entry;
            float hd = fromTruck ? headingDeg : leg.EntryHeadingDeg;
            leg.Planner.RelaxTruckLimits = false;
            leg.Planner.Truck = Truck;
            leg.Planner.StrictCargo = Strict;
            bool last = i == Legs.Length - 1;
            leg.Planner.CargoGoalIsDelivery = last;
            leg.Status = leg.Planner.Plan(start, hd, leg.Exit, leg.Path,
                Strict && !fromTruck ? leg.EntryPortal : (Vector2?)null,
                Strict && !last ? leg.ExitPortal : (Vector2?)null);
            // A side-road junction can sit closer than SeamInsetM to the tile cut (e.g. a 1.05 m boundary stub on DW671):
            // retry along the same surveyed portal vector with a shorter inset; PortalDirection and SameCut still enforce the exact cut.
            if (Strict && leg.Status == PlanStatus.NoPath && !last)
            {
                Vector2 exitDir = (leg.ExitPortal - leg.Exit).normalized;
                Vector2 shortExit = exitDir != Vector2.zero ? leg.ExitPortal - exitDir * ShortInsetM : leg.Exit;
                Vector2 shortStart = start;
                if (!fromTruck)
                {
                    Vector2 entryDir = (leg.Entry - leg.EntryPortal).normalized;
                    if (entryDir != Vector2.zero) shortStart = leg.EntryPortal + entryDir * ShortInsetM;
                }
                leg.Status = leg.Planner.Plan(shortStart, hd, shortExit, leg.Path,
                    Strict && !fromTruck ? leg.EntryPortal : (Vector2?)null,
                    leg.ExitPortal);
            }
            leg.Relaxed = false;
            if (!Strict && leg.Status == PlanStatus.NoPath)
            {
                // no legal path inside the tile (OSM truck limit on the corridor road, detour outside the corridor):
                // plan over the limit with a penalty and say so (ADR 0302)
                leg.Planner.RelaxTruckLimits = true;
                leg.Status = leg.Planner.Plan(start, hd, leg.Exit, leg.Path);
                leg.Planner.RelaxTruckLimits = false;
                leg.Relaxed = leg.Status == PlanStatus.Ok;
            }
            if (leg.Status == PlanStatus.AlreadyThere) { leg.Path.Clear(); leg.Status = PlanStatus.Ok; }   // truck already at the seam
            if (Strict && leg.Status == PlanStatus.Ok &&
                ((i > 0 && !fromTruck && Legs[i - 1].Planned && !Joins(Legs[i - 1], leg)) ||
                 (!last && Legs[i + 1].Planned && !Joins(leg, Legs[i + 1]))))
                leg.Status = PlanStatus.NoPath;
            leg.PlanMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            TotalPlanMs += leg.PlanMs;
            leg.Planned = leg.Status == PlanStatus.Ok;
            return leg.Planned;
        }

        static bool Joins(Leg from, Leg to)
        {
            if (from.Path.DirectedCount == 0 || to.Path.DirectedCount == 0 ||
                from.Path.Count == 0 || to.Path.Count == 0) return false;
            int a = from.Path.Directed[from.Path.DirectedCount - 1], b = to.Path.Directed[0];
            var ga = from.Graph; var gb = to.Graph;
            return SameCut(ga.NodePos[ga.EndNode(a)], gb.NodePos[gb.StartNode(b)], from, to) &&
                SameCut(from.Path.Points[from.Path.Count - 1], to.Path.Points[0], from, to) &&
                Vector2.Dot(ga.DirectionAt(a, ga.GeomLength(a >> 1), 1f), gb.DirectionAt(b, 0f, 1f)) > 0.5f;
        }

        static bool SameCut(Vector2 end, Vector2 start, Leg from, Leg to)
        {
            // Same cut through the road, allowing float coordinates in different tile frames (WORKING_VALUE).
            const double toleranceM = 0.05;
            double dx = (from.AnchorX - to.AnchorX) + end.x - start.x;
            double dy = (from.AnchorY - to.AnchorY) + end.y - start.y;
            return dx * dx + dy * dy <= toleranceM * toleranceM;
        }

        ushort Intern(string s)
        {
            s ??= "";
            if (m_NameIx.TryGetValue(s, out ushort v)) return v;
            if (m_Names.Count >= ushort.MaxValue) return 0;
            v = (ushort)m_Names.Count;
            m_Names.Add(s);
            m_NameIx[s] = v;
            return v;
        }

        public string NameOf(ushort i) => i < m_Names.Count ? m_Names[i] : "";
        public int NameCount => m_Names.Count;

        /// <summary>Trip street names as a graph-shaped lookup for <see cref="Game.Core.Navigation.NavVoice"/> (it reads only
        /// <c>Names</c>): the Combined path's name indices are TRIP indices, not the start region graph's (build #6: voice
        /// threw IndexOutOfRange in RingName after the first region change). Rebuilt only when new names were interned.</summary>
        public RouteGraph NamesGraph
        {
            get
            {
                if (m_NamesGraph.Names.Length != m_Names.Count) m_NamesGraph.Names = m_Names.ToArray();
                return m_NamesGraph;
            }
        }
        readonly RouteGraph m_NamesGraph = new RouteGraph();

        /// <summary>Trip street index of a street index of the current leg's graph (the street under the truck).</summary>
        public ushort MapCurrentName(ushort graphName)
        {
            if (Current < 0) return 0;
            var m = Legs[Current].NameMap;
            return m != null && graphName < m.Length ? m[graphName] : (ushort)0;
        }

        /// <summary>
        /// Concatenates the planned legs from the current one to the goal into <see cref="Combined"/>, in the frame of the
        /// tile with origin (<paramref name="frameX"/>, <paramref name="frameY"/>). Stops at the first unplanned leg.
        /// Allocates only when the combined path needs more capacity. Returns the number of legs composed.
        /// </summary>
        public int Compose(double frameX, double frameY)
        {
            int from = Current >= 0 ? Current : m_From;
            int points = 16, edges = 4;
            for (int i = from; i < Legs.Length && Legs[i].Planned; i++) { points += Legs[i].Path.Count; edges += Legs[i].Path.ManCount; }
            var c = Combined;
            if (c == null || c.Points.Length < points || c.ManPoint.Length < edges + 4)
            {
                int ver = c != null ? c.Version : 0;
                int planVer = c != null ? c.PlanVersion : 0;
                c = Combined = new RoutePath(points + points / 2, edges + edges / 2 + 8);
                c.Version = ver + 1;
                c.PlanVersion = planVer;
            }
            int keepPlan = c.PlanVersion;
            c.Clear();
            c.PlanVersion = keepPlan;   // Compose rebuilds the drawn path; it is not a new plan unless the current leg changed
            HasTimedHgv = false;
            int legs = 0;
            float cost = 0f;
            for (int i = from; i < Legs.Length; i++)
            {
                var leg = Legs[i];
                if (!leg.Planned) break;
                var p = leg.Path;
                HasTimedHgv = HasTimedHgv || UsesTimedHgv(leg.Graph, p);
                var off = new Vector2((float)(leg.AnchorX - frameX), (float)(leg.AnchorY - frameY));
                int b = c.Count;
                // ADR 0307: chainage of the leg's first point in the combined path (after the straight seam join)
                float sBase = b > 0 && p.Count > 0 ? c.S[b - 1] + Vector2.Distance(c.Points[b - 1], p.Points[0] + off) : 0f;
                // seam: the previous leg ended SeamInsetM before the seam, this one starts SeamInsetM after - straight join
                for (int k = 0; k < p.Count; k++)
                {
                    ushort nm = p.Name[k] < leg.NameMap.Length ? leg.NameMap[p.Name[k]] : (ushort)0;
                    c.Add(p.Points[k] + off, nm, p.Limit[k], p.Class[k]);
                }
                bool last = i == Legs.Length - 1;
                for (int k = 0; k < p.ManCount; k++)
                {
                    if (p.ManType[k] == Maneuver.Arrive && !last) continue;   // the seam is not an arrival
                    int pointBase = b - (b > 0 && p.Count > 0 && (p.Points[0] + off - c.Points[b - 1]).sqrMagnitude < 1e-4f ? 1 : 0);
                    int pt = Mathf.Clamp(pointBase + p.ManPoint[k], 0, c.Count - 1);
                    ushort mn = p.ManName[k] < leg.NameMap.Length ? leg.NameMap[p.ManName[k]] : (ushort)0;
                    // ManIn is a directed edge of THIS leg's graph. MiniMap draws lanes from the current tile graph,
                    // so only the current leg may keep its incoming edge; later legs stay -1 (no empty lane bar).
                    int inDir = (Current >= 0 && i == Current) ? p.ManIn[k] : -1;
                    c.AddManeuver(pt, p.ManType[k], p.ManTurn[k], p.ManExit[k], mn, inDir);
                    int m = c.ManCount - 1;
                    c.ManEndPoint[m] = Mathf.Clamp(pointBase + p.ManEndPoint[k], 0, c.Count - 1);
                    c.ManLaneCount[m] = p.ManLaneCount[k]; c.ManLaneCls[m] = p.ManLaneCls[k];
                    c.ManLanesAllowed[m] = p.ManLanesAllowed[k]; c.ManLanesRec[m] = p.ManLanesRec[k];
                }
                for (int k = 0; k < p.RestrCount; k++)
                {
                    var r = p.Restr[k];
                    r.S0 += sBase; r.S1 += sBase; r.Pos += off;
                    r.Name = r.Name < leg.NameMap.Length ? leg.NameMap[r.Name] : (ushort)0;
                    c.AddRestriction(r);
                }
                cost += p.CostSeconds;
                if (last) c.Destination = p.Destination + off;
                legs++;
            }
            if (legs > 0 && from + legs < Legs.Length)   // partial (still planning): destination = end of what is known
                c.Destination = c.Count > 0 ? c.Points[c.Count - 1] : Vector2.zero;
            c.DestinationName = m_LabelName;
            c.CostSeconds = cost;
            c.Version++;
            // Re-planning the current leg is a new route for the voice; appending later legs or switching tile is not.
            int legVer = -1;
            if (Current >= 0 && Legs[Current].Path != null) legVer = Legs[Current].Path.Version;
            if (m_ComposeCurrent != int.MinValue && Current == m_ComposeCurrent && legVer != m_ComposeLegVer)
                c.PlanVersion++;
            m_ComposeCurrent = Current;
            m_ComposeLegVer = legVer;
            ComposeCount++;
            return legs;
        }

        /// <summary>Goal in the frame of the tile with origin (frameX, frameY).</summary>
        public Vector2 GoalIn(double frameX, double frameY)
        {
            var last = Legs[Legs.Length - 1];
            return GoalLocal + new Vector2((float)(last.AnchorX - frameX), (float)(last.AnchorY - frameY));
        }

        /// <summary>Length [m] of the planned legs from the current one (diagnostics).</summary>
        public float PlannedLength()
        {
            float s = 0f;
            for (int i = Mathf.Max(0, Current); i < Legs.Length; i++) if (Legs[i].Planned) s += Legs[i].Path.Length;
            return s;
        }
    }
}
