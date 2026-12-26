// Roundabout exit numbers (M35 point 4): Maneuver.Roundabout carries the exit number (counted in the driving
// direction, vehicle-accessible exits only) and the guidance state exposes it (NavGuidance.NextExit) without GC
// allocation. Tested on the two region roundabouts: Rondo Putry and Rondo Pamięci Bieżeństwa.
using Game.Core.Navigation;
using UnityEngine;
using Xunit;

namespace NavRunner.Tests
{
    public class RoundaboutExitTests
    {
        const string Region = "bialystok-industrial-c";

        [Fact]
        public void Banner_FollowsSpeedJunctionAndBrakingThroughTheExit()
        {
            var p = new RoutePath(4, 3);
            foreach (int y in new[] { 0, 1300, 1450, 1900 }) p.Add(new Vector2(0, y), 0, 50);
            p.AddManeuver(1, Maneuver.Roundabout, 0, 3, 0, 0);
            p.ManEndPoint[0] = 2;
            p.ManLaneCount[0] = 2;
            p.ManLanesAllowed[0] = 1;
            p.AddManeuver(3, Maneuver.Arrive, 0, 0, 0);
            var tracker = new RouteTracker();
            NavGuidance g = default;
            TurnStage At(float metres, float speed)
            {
                tracker.Update(p, new Vector2(0, 1300 - metres), 0, speed, 0.02f, ref g);
                return g.Stage;
            }
            Assert.Equal(TurnStage.Preview, At(1200, 22));
            Assert.False(g.ShowLanes);
            Assert.Equal(TurnStage.Preview, At(280, 5));
            Assert.Equal(TurnStage.Prepare, At(280, 14));
            Assert.True(g.ShowLanes);
            Assert.Equal(TurnStage.Prepare, At(250, 1));
            Assert.Equal(TurnStage.Execute, At(60, 10));
            Assert.Equal(TurnStage.Execute, At(55, 0));
            Assert.Equal(TurnStage.Execute, At(-5, 5));
            Assert.Equal(145f, g.NextM);
            Assert.Equal(3, g.NextExit);
            Assert.False(g.ShowLanes);
            Assert.Equal(TurnStage.Preview, At(-160, 5));
            p.ManType[0] = Maneuver.Right;
            tracker.Reset();
            Assert.Equal(TurnStage.Preview, At(280, 14));
            Assert.Equal(TurnStage.Prepare, At(60, 10));
            Assert.Equal(TurnStage.Execute, At(45, 10));
            Assert.Equal(TurnStage.Preview, At(400, 10));
            p.ManIn[0] = -1;
            Assert.Equal(TurnStage.Prepare, At(100, 8));
            Assert.False(g.ShowLanes);
        }

        // Anchors (region metres): Andersa near Rondo Putry, Kombatantów, Andersa NW carriageway, Rondo Putry ring.
        static readonly Vector2 k_Andersa = new Vector2(-225.64f, -239.35f);
        static readonly Vector2 k_Kombatantow = new Vector2(-1.7f, -897.8f);
        static readonly Vector2 k_AndersaNW = new Vector2(-320f, -162f);
        static readonly Vector2 k_PutryRing = new Vector2(-555.60f, -10.18f);

        static int RoundaboutMan(RoutePath p)
        {
            for (int k = 0; k < p.ManCount; k++) if (p.ManType[k] == Maneuver.Roundabout) return k;
            return -1;
        }

        [Fact]
        public void Putry_Exit2ToTysiaclecia()
        {
            var g = RouteGraph.Load(Region);
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(k_Andersa, float.NaN, new Vector2(-205.02f, -854.88f), p));
            int k = RoundaboutMan(p);
            Assert.True(k >= 0, "route enters Rondo Putry");
            Assert.Equal(2, p.ManExit[k]);
            Assert.Equal("Aleja Tysiąclecia Państwa Polskiego", g.Names[p.ManName[k]]);
        }

        [Fact]
        public void Putry_ExitToRingGoal()
        {
            var g = RouteGraph.Load(Region);
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(k_Andersa, float.NaN, k_PutryRing, p));
            int k = RoundaboutMan(p);
            Assert.True(k >= 0);
            Assert.Equal(2, p.ManExit[k]);
            Assert.Equal("Rondo Krzysztofa Jakuba Putry Wicemarszałka Sejmu RP", g.Names[p.ManName[k]]);
        }

        [Fact]
        public void Biezenstwa_Exit4TurnsRoundToAndersaNW()
        {
            var g = RouteGraph.Load(Region);
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(k_Kombatantow, float.NaN, k_AndersaNW, p));
            int k = RoundaboutMan(p);
            Assert.True(k >= 0, "route enters Rondo Pamięci Bieżeństwa");
            Assert.Equal(4, p.ManExit[k]);
            Assert.True(Mathf.Abs(p.ManTurn[k]) > 150f, "turns round (almost U-turn) at the roundabout");
            Assert.Equal("Generała Władysława Andersa", g.Names[p.ManName[k]]);
        }

        [Fact]
        public void GuidanceState_ExposesNextExit_WithoutAllocation()
        {
            var g = RouteGraph.Load(Region);
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(k_Andersa, float.NaN, new Vector2(-205.02f, -854.88f), p));
            int k = RoundaboutMan(p);
            Assert.True(k >= 0);
            var tr = new RouteTracker();
            var gd = new NavGuidance();
            // warm-up (JIT)
            tr.Update(p, p.Points[0], 0f, 10f, 0.02f, ref gd);
            byte seen = 0;
            GcAllocCounter.AssertZero(() =>
            {
                for (int i = 0; i < p.Count && seen == 0; i++)
                {
                    tr.Update(p, p.Points[i], 0f, 10f, 0.02f, ref gd);
                    if (gd.Next == k) seen = gd.NextExit;
                }
            }, message: "guidance with the exit number allocates nothing");
            Assert.Equal(2, seen);
        }
    }
}
