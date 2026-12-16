using System;
using System.Collections.Generic;
using Game.Core.Navigation;
using UnityEngine;
using static Game.Gameplay.Traffic.TrafficPriority;
using Port = Game.Gameplay.Traffic.TrafficConnector.Port;
using S = Game.Gameplay.Traffic.TrafficSnapshot;

namespace Game.Gameplay.Traffic
{
    // Longitudinal test on the Roundabout fixture. Distances follow edge axes,
    // with the front bumper as reference and the stopped queue at the yield line.
    public static class TrafficScenario
    {
        // WORKING_VALUE: synthetic sections, connector limits, bay station and timeouts.
        const float Setback = 10;
        const double Dt = FollowingController.Tick;
        static readonly TrafficProfiles.Profile Car = TrafficProfiles.Car;
        static Port At(int d) => new Port(d, d == 11 ? 0 : 1, 0,
            new TrafficLane.Section(d < 8 ? 8 : 12, 0));

        static void Check(bool ok, string stage)
        {
            if (!ok) throw new InvalidOperationException(stage);
        }

        public static string[] Run(RouteGraph graph, RouteGraph neighbour, int seed, bool reverse)
        {
            var trace = new List<string>();
            var random = new System.Random(seed);
            var queue = new FollowingController(4 + random.NextDouble(), Car.Length, Car.Length);
            var car = queue[0];
            var bay = new TrafficBay(Car.Length + 1, Car.Width + 1, 1);
            Approach Head(int id, int from, int to)
            {
                Check(TrafficConnector.TryCreate(graph, At(from), At(to), Setback, Car,
                    new Rect(-90, -90, 180, 180), out var path), $"connector {from}->{to}");
                return new Approach(new TrafficConflict.Request(id, path, Car.Length) { FreeExit = Car.Length },
                    from == 8 ? Inlet.East : Inlet.South, from == 8 ? Sign.Yield : Sign.Main);
            }
            var entry = Head(car.Id, 8, 0);
            var ring = Head(queue.Count, 6, 0);
            var exit = Head(car.Id, 0, 11);
            var zones = new TrafficConflict(entry.Claim.Path, ring.Claim.Path, exit.Claim.Path);
            var circle = new TrafficCircle(graph, zones, 2);
            TrafficPortal portal = null;
            int tick = 0;
            void Log(string action) => trace.Add(FormattableString.Invariant(
                $"seed={seed} tick={tick} id={car.Id} {action} zones={zones.Active} tail={portal?.Tail.HasValue == true} bay={bay.Owner?.Id ?? -1} parked={bay.Parked}"));
            void Step(bool stop)
            {
                Check(++tick <= 3000, "scenario timeout");
                queue.Step(stop);
            }
            while (car.Speed > 0 || queue[1].Speed > 0) Step(true);
            double line = car.Front;
            Log("jam");
            void Select(Approach head, bool leaving)
            {
                var p = head.Claim.Path.From;
                Check(circle.Choose(p.Directed, p.Lane, leaving,
                    new[] { new TrafficCircle.Option(head, 0) }) == head, "lane choice");
            }
            Select(entry, false);
            Select(ring, false);
            if (reverse) circle.Resolve(ring, entry);
            else circle.Resolve(entry, ring);
            Log($"entry={entry.State} ring={ring.Claim.Id}:{ring.State}");
            Check(entry.State == Decision.Yield && ring.State == Decision.Granted, "priority");
            double rear = -2 * Setback - Car.Length;
            while (rear <= 0)
            {
                Step(true);
                circle.Resolve(entry);
                Check(entry.State == Decision.Blocked, "occupied ring");
                rear += FollowingController.Cruise * Dt;
            }
            Check(zones.Release(ring.Claim.Id, (float)rear), "ring tail");
            Step(true);
            circle.Resolve(entry);
            Check(entry.State == Decision.Granted, "entry");
            Log($"entry={entry.State}");
            double Distance() => car.Front - line;
            void Clear(double end)
            {
                while (Distance() <= end + car.Length) Step(false);
                Check(zones.Release(car.Id, (float)(Distance() - end - car.Length)), "rear clearance");
                Log("released");
            }
            Clear(2 * Setback);
            Check(queue[1].Speed > 0 && queue.MinimumGap >= FollowingController.Clearance - 1e-6, "queue");
            double arc = graph.GeomLength(0);
            while (Distance() < arc) Step(false);
            Select(exit, true);
            circle.Resolve(exit);
            Check(exit.State == Decision.Granted, "exit");
            Log($"exit={exit.State}");
            Clear(arc + 2 * Setback);

            TrafficTick.Agent Position() => new TrafficTick.Agent(car.Id, Distance() - arc - Setback, car.Speed);
            var next = new[] { new TrafficPortal.Endpoint(neighbour,
                new Port(0, 0, 0, At(11).Section), 24, true, () => true) };
            portal = new TrafficPortal(new TrafficPortal.Endpoint(graph, At(11), 24, true, () => true),
                Position(), car.Length);
            void Drive(bool stop)
            {
                Step(stop);
                if (portal.Step(Position(), next))
                {
                    Check(portal.Tail.HasValue && portal.Current.Tile == neighbour, "seam");
                    Log("crossed");
                }
            }
            while (portal.Current.Tile != neighbour || portal.Tail.HasValue) Drive(false);
            Log("tail clear");
            while (portal.Local.S < 20) Drive(false);
            car.WantsExit = true;
            Check(bay.Resolve(new[] { (car, (double)Car.Width) }) == car, "bay reservation");
            Log("reserved");
            while (car.Speed > 0) Drive(true);
            Check(bay.Enter(car), "park");
            Log("parked");
            CheckSnapshot(seed, tick, portal.Local, neighbour, bay);
            int dwell = random.Next(25, 75);
            for (int i = 0; i < dwell; i++) Drive(true);
            double parked = portal.Local.S;
            while (portal.Local.S <= parked + car.Length) Drive(false);
            Check(bay.Exit(car) && bay.Owner == null && !bay.Parked && !car.WantsExit &&
                zones.Active == 0 && !portal.Tail.HasValue && portal.Local.S < neighbour.GeomLength(0), "cleanup");
            Log("finished");
            return trace.ToArray();
        }

        static void CheckSnapshot(int seed, int tick, TrafficTick.Agent local, RouteGraph graph, TrafficBay bay)
        {
            Check(TrafficLane.TrySample(graph, 0, 0, (float)(local.S - Car.Length / 2),
                At(11).Section, out var pose), "bay position");
            var lane = new S.Lane { Tile = "north", Revision = 1 };
            var agent = new S.Agent {
                Id = local.Id, Profile = Car.Type, S = local.S, Bay = "bay", ParkedAt = tick,
                Occupied = new[] { lane }, Route = new[] { lane },
                Bodies = new[] { new S.Body { X = pose.Point.x, Z = pose.Point.z,
                    Length = Car.Length, Width = Car.Width, Height = Car.Height } }
            };
            var snapshot = new S {
                Version = 1, Seed = (uint)seed, Tick = tick, StepSeconds = Dt, GameSeconds = tick * Dt,
                NextId = 3, Agents = new[] { agent }, Signals = Array.Empty<S.Signal>(), Inlets = Array.Empty<S.Inlet>()
            };
            Check(S.Restore(snapshot.Encode(), l => l.Equals(lane), _ => false, out var restored) == S.Status.Loaded &&
                restored.Bays[("north", "bay")] == bay.Owner.Id && restored.Zones.Count == 0, "bay snapshot");
        }
    }
}
