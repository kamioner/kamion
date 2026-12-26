using System;
using System.Linq;
using Game.Gameplay.Traffic;
using UnityEngine;
using Xunit;
using Xunit.Abstractions;
using Box = Game.Gameplay.Traffic.RoadTrafficSim.Box;
using Phase = Game.Gameplay.Traffic.RoadTrafficSim.Phase;

namespace TrafficRunner.Tests
{
    /// <summary>A 16.5 m combination on the last kilometres of etap2-powrot. Kinematic: it tests the traffic, not the truck.</summary>
    sealed class Truck
    {
        public const float Dt = 0.02f;
        const float Behind = 6.2f;               // tractor centre -> trailer centre when straight
        readonly RoadTrafficSection m_Path = World.Drive;
        public float S, Lateral = 1.75f, WantLateral = 1.75f, Speed, Cap, Braking = 1.5f;
        public bool Stop;
        float m_LateralSpeed;
        int m_Hint;
        double m_Tx, m_Ty;
        bool m_HasTrailer;
        public RoadTrafficSim.View View;
        public float Remaining => m_Path.Length - S;

        public Truck(float remaining, float capKmh) { S = m_Path.Length - remaining; Cap = capKmh / 3.6f; Move(0f); }

        public void Move(float dt)
        {
            float want = Stop ? 0f : Mathf.Min(Cap, m_Path.SpeedAt(S, ref m_Hint));
            Speed = Mathf.Clamp(want, Speed - (Stop ? Braking : 1.5f) * dt, Speed + 0.4f * dt);
            Speed = Mathf.Max(0f, Speed);
            S += Speed * dt;
            float step = Mathf.Min(1.0f, 0.15f * Speed) * dt, old = Lateral;
            Lateral += Mathf.Clamp(WantLateral - Lateral, -step, step);
            m_LateralSpeed = dt > 0f ? (Lateral - old) / dt : 0f;

            m_Path.Point(S, Lateral, ref m_Hint, out double x, out double y, out float dx, out float dy);
            ref Box t = ref View.Tractor;
            t.X = x; t.Y = y; t.Dx = dx; t.Dy = dy; t.HalfLength = 3f; t.HalfWidth = 1.275f;
            t.Vx = dx * Speed + dy * m_LateralSpeed; t.Vy = dy * Speed - dx * m_LateralSpeed;
            if (!m_HasTrailer) { m_Tx = x - dx * Behind; m_Ty = y - dy * Behind; m_HasTrailer = true; }
            double ex = x - m_Tx, ey = y - m_Ty, len = Math.Sqrt(ex * ex + ey * ey);
            m_Tx = x - ex / len * Behind; m_Ty = y - ey / len * Behind;
            View.HasTrailer = true;
            View.Trailer = new Box { X = m_Tx, Y = m_Ty, Dx = (float)(ex / len), Dy = (float)(ey / len), HalfLength = 6.8f, HalfWidth = 1.275f, Vx = t.Vx, Vy = t.Vy };
            View.CameraDx = dx; View.CameraDy = dy;
        }
    }

    public class DriveTests
    {
        /// <summary>The player turns round and drives against the traffic: cars stop in front and are cleared, nobody waits for ever.</summary>
        [Fact]
        public void WrongWayTruck_IsNotBlockedForEver()
        {
            var lane = World.Sections.Where(s => s.Route == "etap2-tam").OrderByDescending(s => s.Length).First();
            var sim = Sim(21);
            float at = 1500f, waited = 0f, longest = 0f; int hint = 0;
            for (float t = 0; t < 900f && at > 300f; t += Truck.Dt)
            {
                bool free = true;
                var v = new RoadTrafficSim.View { HasTrailer = true };
                lane.Point(at, 1.75f, ref hint, out v.Tractor.X, out v.Tractor.Y, out float dx, out float dy);
                lane.Point(at + 6.2f, 1.75f, ref hint, out v.Trailer.X, out v.Trailer.Y, out _, out _);
                for (int i = 0; i < sim.Capacity; i++)
                {
                    var c = sim[i];
                    float d = (float)Math.Sqrt(Math.Pow(c.Pose.X - v.Tractor.X, 2) + Math.Pow(c.Pose.Y - v.Tractor.Y, 2));
                    if (c.Phase != Phase.Free && d < 30f && Math.Abs(c.Lateral - 1.75f) < 2f && c.S < at) free = false;
                }
                float speed = free ? 5f : 0f;
                v.Tractor.Dx = v.Trailer.Dx = v.CameraDx = -dx; v.Tractor.Dy = v.Trailer.Dy = v.CameraDy = -dy;
                v.Tractor.HalfLength = 3f; v.Trailer.HalfLength = 6.8f; v.Tractor.HalfWidth = v.Trailer.HalfWidth = 1.275f;
                v.Tractor.Vx = v.Trailer.Vx = -dx * speed; v.Tractor.Vy = v.Trailer.Vy = -dy * speed;
                at -= speed * Truck.Dt;
                waited = free ? 0f : waited + Truck.Dt; longest = Mathf.Max(longest, waited);
                sim.Step(Truck.Dt, v);
            }
            _out.WriteLine($"pod prad: najdluzsze czekanie {longest:F0} s, kontakty {sim.Contacts}, dojechal do {at:F0}");
            Assert.Equal(0, sim.Contacts);
            Assert.True(at <= 300f, "zablokowany na " + at);
            Assert.True(longest < 60f);
        }

        // Docs/studio/swiat.md: proposed start of the short first job, metres before the dock.
        const float StartM = 5725f, EndM = 1450f;
        readonly ITestOutputHelper _out;
        static Action<string> Trace;
        public DriveTests(ITestOutputHelper o) { _out = o; Trace = Environment.GetEnvironmentVariable("TRAFFIC_TRACE") == "1" ? o.WriteLine : (Action<string>)null; }

        static RoadTrafficSim Sim(uint seed, RoadTrafficConfig c = null) => new RoadTrafficSim(World.Sections, c ?? World.Config, seed);

        struct Result { public float Seconds, HardestBrake, LongestStop; public int MaxCars; }

        [Fact]
        public void LookingBackAfterAPassDoesNotSendACarPastTheEndOfItsRoad()
        {
            var lane = World.Sections.Where(s => s.Route == "etap2-tam").OrderByDescending(s => s.Length).First();
            var sim = new RoadTrafficSim(new[] { lane }, World.Config, 21);
            int hint = 0;
            lane.Point(lane.Length - 200, 0, ref hint, out double x, out double y, out _, out _);
            World.Drive.Project(x, y, out float s, out _, out _);
            var v = new Truck(World.Drive.Length - s, 0).View;
            float furthest = 0;
            for (int i = 0; i < 5000; i++)
            {
                sim.Step(Truck.Dt, v);
                if (sim.Released == 0) continue;
                sim.Releasing = false;
                var car = sim[0];
                if (car.Phase == Phase.Free) break;
                if (car.S > lane.Length - 8) { v.CameraDx = -v.Tractor.Dx; v.CameraDy = -v.Tractor.Dy; }
                furthest = Math.Max(furthest, car.S + RoadTrafficSim.CarHalfLength);
            }
            Assert.True(furthest <= lane.Length, $"Front beyond the road section by {furthest - lane.Length:F2} m");
            Assert.Equal(1, sim.MetOncoming);
            Assert.Equal(0, sim.VisibleRemovals);
        }

        /// <summary>Runs until the truck is past the last section; checks car against car and car against truck independently of the sim.</summary>
        static Result Run(RoadTrafficSim sim, Truck truck, Action<float, Truck, RoadTrafficSim> driver = null, float maxSeconds = 1500f)
        {
            var r = new Result(); int last = -1, seen = 0;
            for (; truck.Remaining > EndM && r.Seconds < maxSeconds; r.Seconds += Truck.Dt)
            {
                driver?.Invoke(r.Seconds, truck, sim);
                truck.Move(Truck.Dt);
                sim.Step(Truck.Dt, truck.View);
                if (sim.VisibleRemovals != seen) { seen = sim.VisibleRemovals; Trace?.Invoke($"t={r.Seconds:F1} ZNIKNAL na oczach: sekcja {sim.LastRemovalSection} s={sim.LastRemovalS:F0} stal {sim.LastRemovalStuckS:F0} s, zestaw do celu {truck.Remaining:F0} v={truck.Speed:F1}"); }
                r.MaxCars = Math.Max(r.MaxCars, sim.ActiveCount);
                for (int i = 0; i < sim.Capacity; i++)
                {
                    var a = sim[i];
                    if (a.Phase != Phase.Driving) continue;
                    if (a.Acceleration < -5f && Trace != null && a.Generation * 100 + i != last) { last = a.Generation * 100 + i; Trace($"t={r.Seconds:F1} hamuje sekcja {a.Section} {sim.Sections[a.Section].Route} s={a.S:F0}/{sim.Sections[a.Section].Length:F0} v={a.Speed:F1} lat={a.Lateral:F1} zestaw do celu {truck.Remaining:F0} v={truck.Speed:F1} lat={truck.Lateral:F1} d={Math.Sqrt(Math.Pow(a.Pose.X - truck.View.Tractor.X, 2) + Math.Pow(a.Pose.Y - truck.View.Tractor.Y, 2)):F0}"); }
                    r.HardestBrake = Mathf.Min(r.HardestBrake, a.Acceleration);
                    Assert.False(RoadTrafficSim.Overlap(a.Pose, truck.View.Tractor, 0f) || RoadTrafficSim.Overlap(a.Pose, truck.View.Trailer, 0f),
                        $"auto w zestawie, t={r.Seconds:F1}");
                    for (int j = i + 1; j < sim.Capacity; j++)
                        if (sim[j].Phase == Phase.Driving) Assert.False(RoadTrafficSim.Overlap(a.Pose, sim[j].Pose, 0f), $"auto w aucie, t={r.Seconds:F1}");
                }
            }
            Assert.True(r.Seconds < maxSeconds, "zestaw nie dojechal");
            return r;
        }

        [Fact]
        public void TwentyDrives_MeetAtLeastFiveCars_WithoutOneCrash()
        {
            for (uint seed = 1; seed <= 20; seed++)
            {
                var sim = Sim(seed * 7919);
                float cap = 50f + (seed - 1) % 5 * 8f;                         // 50 .. 82 km/h
                var r = Run(sim, new Truck(StartM, cap));
                _out.WriteLine($"nr {seed,2} do {cap:F0} km/h: {r.Seconds,4:F0} s, z naprzeciwka {sim.MetOncoming,2}, wyprzedzilo {sim.MetSameWay}, wypuszczone {sim.Released}, naraz {r.MaxCars}, najmocniejsze hamowanie {-r.HardestBrake:F1} m/s2, znikniecia na oczach {sim.VisibleRemovals}");
                Assert.True(sim.MetOncoming >= 5, $"nr {seed}: z naprzeciwka tylko {sim.MetOncoming}");
                Assert.Equal(0, sim.Contacts);
                Assert.Equal(0, sim.VisibleRemovals);
            }
        }

        [Fact]
        public void NervousDriver_StopsAndChangesLanes_StillNoCrash()
        {
            int stops = 0, moves = 0, met = 0, popped = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var random = new System.Random((int)seed);
                var sim = Sim(seed * 104729);
                float until = 0f, next = 10f;
                Run(sim, new Truck(StartM, 60f + seed % 4 * 10f), (t, truck, s) =>
                {
                    if (truck.Stop && t > until) truck.Stop = false;
                    if (t < next) return;
                    next = t + 8f + 25f * (float)random.NextDouble();
                    if (random.Next(3) == 0) { truck.Stop = true; truck.Braking = random.Next(2) == 0 ? 2f : 6.5f; until = t + 5f + random.Next(60); stops++; return; }
                    if (truck.WantLateral > 0f && MirrorIsClear(truck, s)) { truck.WantLateral = -1.75f; moves++; }
                    else truck.WantLateral = 1.75f;
                });
                Assert.Equal(0, sim.Contacts);
                met += sim.MetOncoming + sim.MetSameWay; popped += sim.VisibleRemovals;
            }
            _out.WriteLine($"20 przejazdow: {stops} zatrzyman, {moves} zmian pasa, miniete auta {met}, znikniecia na oczach {popped}");
            Assert.True(popped <= 2, "znikniecia na oczach: " + popped);
        }

        // What the player sees in the left mirror before moving out: nothing beside or closing in within 70 m.
        static bool MirrorIsClear(Truck truck, RoadTrafficSim sim)
        {
            var t = truck.View.Tractor;
            for (int i = 0; i < sim.Capacity; i++)
            {
                if (sim[i].Phase != Phase.Driving) continue;
                float x = (float)(sim[i].Pose.X - t.X), y = (float)(sim[i].Pose.Y - t.Y);
                float along = x * t.Dx + y * t.Dy, side = Mathf.Abs(x * t.Dy - y * t.Dx);
                if (side < 6f && along > -70f && along < 15f) return false;
            }
            return true;
        }

        [Fact]
        public void TruckLeftAcrossTheRoad_CarsStopAndAreClearedAway()
        {
            // The combination stands in the middle of the long straight, across both lanes, for ten minutes.
            var sim = Sim(5);
            var truck = new Truck(3600f, 60f);
            var view = truck.View;
            Turn(ref view.Tractor, 80f); Turn(ref view.Trailer, 80f);
            view.Trailer.X = view.Tractor.X - view.Tractor.Dx * 6.2; view.Trailer.Y = view.Tractor.Y - view.Tractor.Dy * 6.2;
            float longest = 0f; var still = new float[sim.Capacity];
            for (float t = 0; t < 600f; t += Truck.Dt)
            {
                sim.Step(Truck.Dt, view);
                for (int i = 0; i < sim.Capacity; i++)
                {
                    still[i] = sim[i].Phase == Phase.Driving && sim[i].Speed < 0.3f && Ahead(view, sim[i].Pose) ? still[i] + Truck.Dt : 0f;
                    longest = Mathf.Max(longest, still[i]);
                }
            }
            _out.WriteLine($"wypuszczone {sim.Released}, najdluzszy postoj {longest:F0} s, kontakty {sim.Contacts}");
            Assert.Equal(0, sim.Contacts);
            Assert.True(longest <= 41f, "auto stalo " + longest);
        }

        static bool Ahead(in RoadTrafficSim.View v, in Box b)
        {
            double x = b.X - v.Tractor.X, y = b.Y - v.Tractor.Y;
            return x * v.Tractor.Dx + y * v.Tractor.Dy > 0 && Math.Abs(x * v.Tractor.Dy - y * v.Tractor.Dx) < 6;
        }

        static void Turn(ref Box b, float deg)
        {
            float c = Mathf.Cos(deg * Mathf.Deg2Rad), s = Mathf.Sin(deg * Mathf.Deg2Rad), dx = b.Dx;
            b.Dx = c * dx - s * b.Dy; b.Dy = s * dx + c * b.Dy; b.Vx = b.Vy = 0f;
        }

        [Fact]
        public void PlayerRamsACar_ItBecomesLooseAndIsRemovedLater()
        {
            var sim = Sim(11);
            var truck = new Truck(4200f, 80f);
            RoadTrafficSim.Car hit = null;
            for (float t = 0; t < 120f && hit == null; t += Truck.Dt)
            {
                truck.Move(Truck.Dt); sim.Step(Truck.Dt, truck.View);
                for (int i = 0; i < sim.Capacity; i++)
                {
                    var c = sim[i];
                    if (c.Phase != Phase.Driving || Math.Abs(c.Pose.X - truck.View.Tractor.X) + Math.Abs(c.Pose.Y - truck.View.Tractor.Y) > 60) continue;
                    var v = truck.View; v.Tractor.X = c.Pose.X; v.Tractor.Y = c.Pose.Y;   // a jump of the truck onto the car = recovery ...
                    if (Math.Abs(v.Tractor.X - truck.View.Tractor.X) + Math.Abs(v.Tractor.Y - truck.View.Tractor.Y) > 20) continue;
                    sim.Step(Truck.Dt, v); hit = c; break;
                }
            }
            Assert.NotNull(hit);
            Assert.Equal(Phase.Loose, hit.Phase);
            Assert.Equal(1, sim.Contacts);
            for (float t = 0; t < 100f; t += Truck.Dt) { truck.Move(Truck.Dt); sim.Step(Truck.Dt, truck.View); }
            Assert.NotEqual(Phase.Loose, hit.Phase);
        }

        [Fact]
        public void Step_AllocatesNothing()
        {
            var sim = Sim(3); var truck = new Truck(4400f, 80f);
            for (int i = 0; i < 1000; i++) { truck.Move(Truck.Dt); sim.Step(Truck.Dt, truck.View); }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 6000; i++) { truck.Move(Truck.Dt); sim.Step(Truck.Dt, truck.View); }
            long used = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.True(sim.Released > 3);
            Assert.Equal(0, used);
        }

        [Fact]
        public void Step_CostIsSmall()
        {
            var sim = Sim(3); var truck = new Truck(4400f, 80f);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            const int n = 6000;
            for (int i = 0; i < n; i++) { truck.Move(Truck.Dt); sim.Step(Truck.Dt, truck.View); }
            _out.WriteLine($"krok {clock.Elapsed.TotalMilliseconds * 1000 / n:F1} us (.NET, ta maszyna, Debug; nie pomiar gry)");
        }

        [Fact]
        public void Teleport_EmptiesTheRoad_AndZeroCarsMeansNoTraffic()
        {
            var sim = Sim(3); var truck = new Truck(4400f, 80f);
            for (int i = 0; i < 2000; i++) { truck.Move(Truck.Dt); sim.Step(Truck.Dt, truck.View); }
            Assert.True(sim.ActiveCount > 0);
            sim.Releasing = false;
            sim.Step(Truck.Dt, new Truck(1000f, 80f).View);
            Assert.Equal(0, sim.ActiveCount);

            var off = JsonUtility.FromJson<RoadTrafficConfig>("{\"maxCars\":0,\"routes\":[]}");
            Assert.True(off.Valid);
            var none = Sim(1, off);
            Run(none, new Truck(3000f, 80f));
            Assert.Equal(0, none.Released);
        }

        sealed class EastOf : RoadTrafficSim.IWorld
        {
            public double X;
            public bool Ready(double x, double y) => x < X;
        }

        [Fact]
        public void CarsExistOnlyWhereTheTileIsLoaded()
        {
            var world = new EastOf { X = 774923 };   // dw678-01 not loaded yet
            var sim = new RoadTrafficSim(World.Sections, World.Config, 9, world);
            var truck = new Truck(4400f, 80f);
            for (int i = 0; i < 1500; i++)
            {
                truck.Move(Truck.Dt); sim.Step(Truck.Dt, truck.View);
                for (int k = 0; k < sim.Capacity; k++)
                    if (sim[k].Phase == Phase.Driving) Assert.True(sim[k].Pose.X < world.X + 20, "auto na niezaladowanym kaflu");
            }
        }
    }
}
