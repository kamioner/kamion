using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Core.Navigation;
using UnityEngine;
using static Game.Core.Navigation.RoutePlanner;

namespace Game.UI.Navigation
{
    // One active destination. A page retry invalidates both the old read and its suspended search.
    public sealed class RouteWorkQueue
    {
        public long Revision { get; private set; }
        public long PageRead { get; private set; }
        public long PublishedRevision { get; private set; }
        public int ExpandedThisFrame { get; private set; }
        public int TotalExpanded { get; private set; }
        public PlanStatus Status { get; private set; }
        public bool Pending { get; private set; }
        public bool Relaxed { get; private set; }
        public double WorkMs { get; private set; }
        public readonly int Limit;
        int frame = -1;
        bool waiting, tile, strict, delivery, triedShortExit;
        Vector2 start, goal;
        float heading;
        Vector2? exit;
        TruckLimits truck;
        Search search;
        IEnumerator<PlanStatus?> steps;

        public RouteWorkQueue(int limit)
        {
            if (limit <= 0) throw new ArgumentOutOfRangeException(nameof(limit));
            Limit = limit;
        }

        public void Cancel()
        {
            Revision++;
            Pending = waiting = false;
            steps?.Dispose();
            steps = null;
        }

        public long Begin(Vector2 position, float headingDeg, Vector2 destination, TruckLimits limits,
            bool allowTileExit = false, bool strictCargo = false, bool last = true, Vector2? exitPortal = null)
        {
            Cancel();
            start = position;
            heading = headingDeg;
            goal = destination;
            truck = limits;
            tile = allowTileExit;
            strict = strictCargo;
            delivery = last;
            exit = exitPortal;
            WorkMs = TotalExpanded = 0;
            Pending = true;
            Reload(Revision);
            return Revision;
        }

        public long Reload(long revision)
        {
            if (!Pending || revision != Revision) return 0;
            steps?.Dispose();
            steps = null;
            Relaxed = false;
            waiting = true;
            return ++PageRead;
        }

        public bool Supply(long revision, long read, RouteGraph graph, RoutePlanner planner = null)
        {
            if (!waiting || revision != Revision || read != PageRead) return false;
            waiting = false;
            if (graph == null)
            {
                Pending = false;
                Status = PlanStatus.NoPath;
                return true;
            }
            if (search == null || search.Graph != graph) search = new Search(graph, planner);
            search.Truck = truck;
            search.AllowTileExit = tile;
            search.StrictCargo = strict;
            search.CargoGoalIsDelivery = delivery;
            search.RelaxTruckLimits = false;
            triedShortExit = false;
            steps = search.Run(start, heading, goal, search.Path, null, exit);
            return true;
        }

        // A null yield follows each expansion. Resume only if the current frame still has credit.
        public bool Tick(long revision, long read, RoutePath output)
        {
            if (frame != Time.frameCount)
            {
                frame = Time.frameCount;
                ExpandedThisFrame = 0;
            }
            if (!Pending || waiting || revision != Revision || read != PageRead) return false;
            long time = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                while (ExpandedThisFrame < Limit)
                {
                    if (!steps.MoveNext()) throw new InvalidOperationException("Missing route status");
                    if (!steps.Current.HasValue)
                    {
                        ExpandedThisFrame++;
                        TotalExpanded++;
                        continue;
                    }
                    Status = steps.Current.Value;
                    steps.Dispose();
                    steps = null;
                    // Same strict portal retry as NavTrip.PlanLeg, within this frame's remaining budget.
                    if (Status == PlanStatus.NoPath && tile && strict && !delivery && exit.HasValue && !triedShortExit)
                    {
                        triedShortExit = true;
                        Vector2 dir = (exit.Value - goal).normalized;
                        Vector2 nearExit = dir != Vector2.zero ? exit.Value - dir * NavTrip.ShortInsetM : goal;
                        steps = search.Run(start, heading, nearExit, search.Path, null, exit);
                        continue;
                    }
                    if (Status == PlanStatus.NoPath && tile && !strict && !search.RelaxTruckLimits)
                    {
                        search.RelaxTruckLimits = true;
                        steps = search.Run(start, heading, goal, search.Path, null, null);
                        continue;
                    }
                    Pending = false;
                    if (Status == PlanStatus.Ok)
                    {
                        output.CopyFrom(search.Path);
                        Relaxed = search.RelaxTruckLimits;
                        PublishedRevision = revision;
                    }
                    return true;
                }
                return false;
            }
            finally
            {
                WorkMs += (System.Diagnostics.Stopwatch.GetTimestamp() - time) * 1000.0 /
                    System.Diagnostics.Stopwatch.Frequency;
            }
        }

        // Mirrors RoutePlanner.PlanInto. Bind the internal via-way automaton and the original
        // geometry builders once per graph, never invoke reflection in the expansion loop.
        sealed class Search
        {
            const float PortalToleranceM = 2f;
            public TruckLimits Truck;
            public bool AllowTileExit, StrictCargo, CargoGoalIsDelivery, RelaxTruckLimits;
            public readonly RoutePath Path;
            readonly Func<int, int, int> advance;
            readonly Func<int, int> directed;
            readonly Action<RouteGraph, RoutePath, float, float, Vector2, Vector2> BuildGeometry;
            readonly Action<RouteGraph, RoutePath> BuildManeuvers;

            static T Bind<T>(object target, string name) where T : Delegate =>
                (T)target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
                    .CreateDelegate(typeof(T), target);


            readonly RouteGraph m_G;
            readonly float[] m_Cost;
            readonly int[] m_Parent, m_Stamp;
            readonly bool[] m_Closed;
            readonly int[] m_HeapItem, m_HeapPosition;
            readonly float[] m_HeapKey;
            readonly float m_SecondsPerChordMeter;
            int m_HeapCount, m_Gen;

            public RouteGraph Graph => m_G;
            public Search(RouteGraph g, RoutePlanner planner)
            {
                m_G = g;
                Path = RoutePath.For(g);
                int n = Path.Directed.Length - 3; // RoutePath.For reserves four slots beyond SearchStateCount.
                advance = Bind<Func<int, int, int>>(g, "AdvanceSearchState");
                directed = Bind<Func<int, int>>(g, "SearchDirected");
                var builder = planner ?? new RoutePlanner(g, false);
                BuildGeometry = Bind<Action<RouteGraph, RoutePath, float, float, Vector2, Vector2>>(builder, "BuildGeometry");
                BuildManeuvers = Bind<Action<RouteGraph, RoutePath>>(builder, "BuildManeuvers");
                m_Cost = new float[n]; m_Parent = new int[n]; m_Stamp = new int[n]; m_Closed = new bool[n];
                m_HeapItem = new int[n]; m_HeapPosition = new int[n]; m_HeapKey = new float[n];
                {
                    float invMaxSpeed = 3.6f / MaxTruckKmh;
                    float rate = invMaxSpeed;
                    for (int e = 0; e < g.EdgeCount; e++)
                    {
                        float chord = Vector2.Distance(g.NodePos[g.EdgeFrom[e]], g.NodePos[g.EdgeTo[e]]);
                        if (chord > 0f) rate = Mathf.Min(rate, g.CostLength(e) / chord * invMaxSpeed);
                    }
                    m_SecondsPerChordMeter = rate;
                }
            }

            static float PartialTime(float edgeTime, float along, float geomLength) =>
                geomLength > 0f ? edgeTime * Mathf.Clamp01(along / geomLength) : 0f;
            static float SignedTurn(Vector2 inDir, Vector2 outDir) => Vector2.SignedAngle(outDir, inDir);   // + = right (x east, y north)

            float TurnCost(int inDirected, int outDirected)
            {
                var g = m_G;
                Vector2 a = g.DirectionAt(inDirected, g.GeomLength(inDirected >> 1) - 6f, 6f), b = g.DirectionAt(outDirected, 6f, 6f);
                float t = SignedTurn(a, b), at = Mathf.Abs(t);
                if (at < 30f) return 0f;
                if (at > 135f) return SharpTurnS;
                return t > 0f ? RightTurnS : LeftTurnS;
            }

            int Gen()
            {
                if (++m_Gen == int.MaxValue) { System.Array.Clear(m_Stamp, 0, m_Stamp.Length); m_Gen = 1; }
                return m_Gen;
            }

            float CostOf(int s) => m_Stamp[s] == m_Gen ? m_Cost[s] : float.MaxValue;

            void Push(int item, float key)
            {
                int i = m_HeapPosition[item];
                if (i < 0 || i >= m_HeapCount || m_HeapItem[i] != item) i = m_HeapCount++;
                while (i > 0)
                {
                    int p = (i - 1) >> 1;
                    if (m_HeapKey[p] <= key) break;
                    m_HeapItem[i] = m_HeapItem[p]; m_HeapKey[i] = m_HeapKey[p];
                    m_HeapPosition[m_HeapItem[i]] = i;
                    i = p;
                }
                m_HeapItem[i] = item; m_HeapKey[i] = key;
                m_HeapPosition[item] = i;
            }

            int Pop()
            {
                int top = m_HeapItem[0];
                m_HeapPosition[top] = -1;
                int last = --m_HeapCount;
                if (last > 0)
                {
                    int item = m_HeapItem[last]; float key = m_HeapKey[last];
                    int i = 0;
                    while (true)
                    {
                        int c = 2 * i + 1;
                        if (c >= last) break;
                        if (c + 1 < last && m_HeapKey[c + 1] < m_HeapKey[c]) c++;
                        if (m_HeapKey[c] >= key) break;
                        m_HeapItem[i] = m_HeapItem[c]; m_HeapKey[i] = m_HeapKey[c];
                        m_HeapPosition[m_HeapItem[i]] = i;
                        i = c;
                    }
                    m_HeapItem[i] = item; m_HeapKey[i] = key;
                    m_HeapPosition[item] = i;
                }
                return top;
            }

            static float StartAlignment(RouteGraph g, int e, float along, Vector2 heading)
            {
                float c = Vector2.Dot(g.DirectionAt(e * 2, along, 8f), heading);
                return g.IsOneway(e) ? c : Mathf.Abs(c);
            }

            bool CargoEdgeAllowed(RouteGraph g, int edge, bool allowDestination) =>
                (g.EdgeFlags[edge] & RouteGraph.FlagNoTruck) == 0 &&
                (allowDestination || (g.EdgeFlags[edge] & RouteGraph.FlagHgvDestination) == 0) &&
                Truck.Exceeded(g, edge) == LimitKind.None;

            static int PortalDirection(RouteGraph g, int edge, Vector2 portal, Vector2 forward, bool entry)
            {
                for (int d = edge * 2; d <= edge * 2 + (g.IsOneway(edge) ? 0 : 1); d++)
                {
                    int node = entry ? g.StartNode(d) : g.EndNode(d);
                    if ((g.NodeFlags[node] & RouteGraph.FlagNodeBoundary) == 0 ||
                        (g.NodePos[node] - portal).sqrMagnitude > PortalToleranceM * PortalToleranceM) continue;
                    float along = entry ? 0f : g.GeomLength(edge);
                    if (Vector2.Dot(g.DirectionAt(d, along, 1f), forward) > 0f) return d;
                }
                return -1;
            }

            public IEnumerator<PlanStatus?> Run(Vector2 start, float headingDeg, Vector2 goal, RoutePath path,
                Vector2? entryPortal, Vector2? exitPortal)
            {
                var g = m_G;
                path.Clear();
                Vector2 heading = float.IsNaN(headingDeg) ? Vector2.zero
                    : new Vector2(Mathf.Sin(headingDeg * Mathf.Deg2Rad), Mathf.Cos(headingDeg * Mathf.Deg2Rad));
                int se = g.Snap(start, SnapStartM, out float sAlong, out Vector2 sPt, out float sDist);
                if (se < 0) { yield return PlanStatus.StartOffRoad; yield break; }
                if (heading != Vector2.zero && StartAlignment(g, se, sAlong, heading) < SnapHeadingMinCos)
                {
                    int aligned = g.Snap(start, Mathf.Min(SnapStartM, sDist + SnapHeadingExtraM),
                        out float aAlong, out Vector2 aPt, out _, heading: heading);
                    if (aligned >= 0) { se = aligned; sAlong = aAlong; sPt = aPt; }
                }
                int ge = g.Snap(goal, SnapGoalM, out float gAlong, out Vector2 gPt, out _, truckOnly: false, mainComponentOnly: !AllowTileExit);
                if (ge < 0) ge = g.Snap(goal, SnapGoalM, out gAlong, out gPt, out _, truckOnly: false);
                if (ge < 0) { yield return PlanStatus.GoalOffRoad; yield break; }
                bool delivery = CargoGoalIsDelivery && !exitPortal.HasValue;
                bool allowStartDestination = !entryPortal.HasValue || (delivery && se == ge);
                if (StrictCargo && (!CargoEdgeAllowed(g, se, allowStartDestination) || !CargoEdgeAllowed(g, ge, delivery)))
                    { yield return PlanStatus.NoPath; yield break; }
                bool cargoDestinationStart = StrictCargo && (g.EdgeFlags[se] & RouteGraph.FlagHgvDestination) != 0;
                int entryDirection = -1, exitDirection = -1;
                if (entryPortal.HasValue)
                {
                    entryDirection = PortalDirection(g, se, entryPortal.Value, start - entryPortal.Value, true);
                    if (entryDirection < 0) { yield return PlanStatus.NoPath; yield break; }
                    sPt = g.NodePos[g.StartNode(entryDirection)];
                    sAlong = RouteGraph.Reversed(entryDirection) ? g.GeomLength(se) : 0f;
                }
                if (exitPortal.HasValue)
                {
                    exitDirection = PortalDirection(g, ge, exitPortal.Value, exitPortal.Value - goal, false);
                    if (exitDirection < 0) { yield return PlanStatus.NoPath; yield break; }
                    gPt = g.NodePos[g.EndNode(exitDirection)];
                    gAlong = RouteGraph.Reversed(exitDirection) ? 0f : g.GeomLength(ge);
                }
                bool startInTrap = g.EdgeNoReturnMask[se] || g.NodeNoReturnMask[g.EdgeFrom[se]];

                int gen = Gen();
                int goalState = m_Cost.Length - 1;
                m_HeapCount = 0;
                int goalPrev = -1, goalVia = -1;   // goalVia = directed edge that reaches the goal point; goalPrev = its predecessor (-1: start)
                float goalCost = float.MaxValue;
                float seLen = g.GeomLength(se), geLen = g.GeomLength(ge);
                float startTime = g.CostLength(se) / SpeedMs(g, se);
                float goalTime = g.CostLength(ge) / SpeedMs(g, ge);
                float goalForwardTime = PartialTime(goalTime, gAlong, geLen);
                float goalReverseTime = PartialTime(goalTime, geLen - gAlong, geLen);
                int goalFrom = g.EdgeFrom[ge], goalTo = g.EdgeTo[ge];
                bool goalForward = exitDirection < 0 || !RouteGraph.Reversed(exitDirection);
                bool goalReverse = !g.IsOneway(ge) && (exitDirection < 0 || RouteGraph.Reversed(exitDirection));

                float Heuristic(int node)
                {
                    if (m_SecondsPerChordMeter == 0f) return 0f;
                    Vector2 pos = g.NodePos[node];
                    float forward = goalForward
                        ? Vector2.Distance(pos, g.NodePos[goalFrom]) * m_SecondsPerChordMeter + goalForwardTime
                        : float.PositiveInfinity;
                    return goalReverse
                        ? Mathf.Min(forward, Vector2.Distance(pos, g.NodePos[goalTo]) * m_SecondsPerChordMeter + goalReverseTime)
                        : forward;
                }

                for (int dir = 0; dir < 2; dir++)
                {
                    if (dir == 1 && g.IsOneway(se)) continue;
                    int d = se * 2 + dir;
                    if (entryDirection >= 0 && d != entryDirection) continue;
                    float along = dir == 0 ? sAlong : seLen - sAlong;   // distance from the directed start to the truck
                    bool againstHeading = heading != Vector2.zero && Vector2.Dot(g.DirectionAt(d, along, 8f), heading) < -0.2f;
                    if (cargoDestinationStart && g.IsOneway(se) && againstHeading) continue;
                    float pen = againstHeading ? AgainstHeadingS : 0f;
                    if (ge == se && (exitDirection < 0 || d == exitDirection))
                    {
                        float goalAlong = dir == 0 ? gAlong : geLen - gAlong;
                        if (goalAlong >= along - 0.5f)
                        {
                            float c = pen + PartialTime(startTime, goalAlong - along, seLen);
                            if (c < goalCost) { goalCost = c; goalVia = d; goalPrev = -2; }   // -2: direct, no full edge
                        }
                    }
                    if (cargoDestinationStart && se == ge) continue;
                    float cost = pen + PartialTime(startTime, seLen - along, seLen);
                    int seed = advance(-1, d);
                    m_Stamp[seed] = gen; m_Cost[seed] = cost; m_Parent[seed] = -1; m_Closed[seed] = false;
                    Push(seed, cost + Heuristic(g.EndNode(d)));
                }
                if (goalVia >= 0) Push(goalState, goalCost);

                while (m_HeapCount > 0)
                {
                    float key = m_HeapKey[0];
                    int s = Pop();
                    if (s == goalState) break;
                    if (m_Stamp[s] != gen || m_Closed[s]) continue;
                    m_Closed[s] = true;

                    if (key > goalCost) { yield return null; break; }
                    float gs = m_Cost[s];
                    int incoming = directed(s);
                    int node = g.EndNode(incoming), inE = incoming >> 1;
                    bool deadEnd = g.ChoicesAt(node, incoming) == 0;
                    for (int k = g.OutStart[node]; k < g.OutStart[node + 1]; k++)
                    {
                        int d = g.OutDirected[k], e = d >> 1;
                        if (g.StartNode(d) != node) continue;
                        float extra;
                        if (e == inE)
                        {
                            if (!deadEnd) continue;   // no U-turns with a 16.5 m combination, except at a dead end (turning area)
                            extra = DeadEndUTurnS;
                        }
                        else
                        {
                            if (!g.TurnAllowed(inE, node, e)) continue;
                            extra = TurnCost(incoming, d);
                        }
                        int next = advance(s, d);
                        if (next < 0) continue;
                        if ((g.EdgeFlags[e] & RouteGraph.FlagNoTruck) != 0 && e != ge) continue;
                        if (!startInTrap && !AllowTileExit && g.EdgeNoReturnMask[e]) continue;   // ADR 0168: never route into the no-return zone
                        if (StrictCargo)
                        {
                            if (!CargoEdgeAllowed(g, e, delivery && e == ge)) continue;
                        }
                        else if (!EdgeAllowed(g, e, e == ge))
                        {
                            if (!RelaxTruckLimits) continue;
                        }
                        if ((g.EdgeFlags[e] & RouteGraph.FlagRestricted) != 0 && e != ge && e != se) extra += RestrictedS;
                        if (e == ge && (exitDirection < 0 || d == exitDirection))
                        {
                            float c = gs + extra + (RouteGraph.Reversed(d) ? goalReverseTime : goalForwardTime);
                            if (c < goalCost) { goalCost = c; goalVia = d; goalPrev = s; Push(goalState, c); }
                        }
                        if (StrictCargo && (g.EdgeFlags[e] & RouteGraph.FlagHgvDestination) != 0) continue;
                        float nc = gs + extra + g.CostLength(e) / SpeedMs(g, e);
                        if (nc < CostOf(next))
                        {
                            m_Stamp[next] = gen; m_Cost[next] = nc; m_Parent[next] = s; m_Closed[next] = false;
                            Push(next, nc + Heuristic(g.EndNode(d)));
                        }
                    }
                    yield return null;
                }
                if (goalVia < 0) { yield return PlanStatus.NoPath; yield break; }

                int n = 0;
                if (goalPrev >= 0)
                    for (int s = goalPrev; s >= 0; s = m_Parent[s]) { if (n >= path.Directed.Length - 1) { yield return PlanStatus.NoPath; yield break; } n++; }
                if (n + 1 > path.Directed.Length) { yield return PlanStatus.NoPath; yield break; }
                path.DirectedCount = n + 1;
                path.Directed[n] = goalVia;
                int idx = n - 1;
                if (goalPrev >= 0) for (int s = goalPrev; s >= 0; s = m_Parent[s]) path.Directed[idx--] = directed(s);

                path.Destination = gPt;
                path.DestinationName = g.EdgeName[ge];
                path.CostSeconds = goalCost;
                BuildGeometry(g, path, sAlong, gAlong, sPt, gPt);
                if (!entryPortal.HasValue && !exitPortal.HasValue && (path.Count < 2 || path.Length < 5f))
                {
                    path.Clear();
                    path.Destination = gPt; path.DestinationName = g.EdgeName[ge];
                    { yield return PlanStatus.AlreadyThere; yield break; }
                }
                BuildManeuvers(g, path);
                path.Version++;
                path.PlanVersion++;
                yield return PlanStatus.Ok;
            }
        }
    }
}
