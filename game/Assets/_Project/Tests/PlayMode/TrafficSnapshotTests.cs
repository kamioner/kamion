using System;
using Game.Core.Navigation;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using S = Game.Gameplay.Traffic.TrafficSnapshot;
using PassVehicle = Game.Gameplay.Traffic.TrafficPass.Vehicle;
#if UNITY_5_3_OR_NEWER
using UnityEngine.TestTools;
#endif

namespace Game.Tests
{
    public sealed class TrafficSnapshotTests
    {
        // WORKING_VALUE: synthetic straight, fixed step and dwell duration.
        const int Seed = 123, Dwell = 5;
        const float Dt = 0.25f;
        static readonly S.Lane Right = new S.Lane { Tile = "A", Revision = 1, Index = 1 };
        static readonly S.Lane Left = new S.Lane { Tile = "A", Revision = 1 };

        static S Sample()
        {
            var car = new S.Agent {
                Id = 0, Profile = TrafficProfiles.Kind.Car, Speed = 25, S = 57.5, RandomState = 17,
                Occupied = new[] { Right, Left }, Route = new[] { Right },
                Bodies = new[] { new S.Body { X = 55, Vx = 25, Length = 5, Width = 2, Height = 2 } },
                Pass = TrafficPass.Phase.MovingLeft, SignalSeconds = 1, ShiftSeconds = Dt,
                Zones = new[] { "pair" }, PlayerContact = true
            };
            var bus = new S.Agent {
                Id = 2, Profile = TrafficProfiles.Kind.RegionalBus, S = 390, Line = 1,
                Occupied = new[] { Right }, Route = new[] { Right }, Bay = "stop",
                Bodies = new[] { new S.Body { X = 384, Length = 12, Width = 3, Height = 3 } },
                Bus = TrafficBus.Phase.Dwelling, ParkedAt = 5
            };
            return new S {
                Version = 1, Seed = Seed, RandomState = 71, NextId = 3, Tick = 6,
                StepSeconds = Dt, GameSeconds = 6 * Dt, Agents = new[] { bus, car },
                Inlets = new[] { new S.Inlet { Lane = Left, Balance = -12.375m } },
                Signals = new[] { new S.Signal { Lane = Right, RemainingTicks = 7 } }
            };
        }

        [Test]
        public void RebuildAndMigrate()
        {
            var sample = Sample();
            var bytes = sample.Encode();
            Assert.AreEqual(S.Status.Loaded, S.Restore(bytes, l => l.Revision == 1, a => false, out var r));
            CollectionAssert.AreEqual(new[] { 0, 2 }, r.Lanes[Right]);
            CollectionAssert.AreEqual(new[] { 0 }, r.Lanes[Left]);
            Assert.AreEqual(2, r.Bays[("A", "stop")]);
            Assert.AreEqual(0, r.Zones[("A", "pair")]);
            Assert.IsFalse(r.ActiveContacts.Add(0));
            Assert.AreEqual(-12.375m, r.State.Inlets[0].Balance);
            Assert.AreEqual(7, r.State.Signals[0].RemainingTicks);
            Assert.AreEqual(71u, r.State.RandomState);
            var tick = r.CreateTick(3);
            tick.Step(false, (agents, i) => agents[i].Speed, (agents, requests, i) => requests[i]);
            Assert.AreEqual(63.75, tick.Agents[0].S);
            Assert.AreEqual(390, tick.Agents[1].S);
            tick.Register(new TrafficTick.Agent(r.State.NextId, 0, 0));
            Assert.AreEqual(3, tick.Count);

            sample.Agents[1].Route = new[] { Right, new S.Lane { Tile = "B", Revision = 1 } };
            Assert.AreEqual(S.Status.Loaded, S.Restore(sample.Encode(), l => l.Tile != "B", a => false, out r));
            Assert.AreEqual(1, r.ById.Count);
            Assert.IsEmpty(r.Zones);
            Assert.IsEmpty(r.ActiveContacts);
            Assert.AreEqual(3, r.State.NextId);
            Assert.AreEqual(S.Status.Loaded, S.Restore(bytes, l => l.Revision == 2, a => false, out r));
            Assert.IsEmpty(r.ById);
            Assert.IsEmpty(r.State.Signals);
            Assert.IsEmpty(r.State.Inlets);

            const double playerX = 384;
            Assert.AreEqual(S.Status.Loaded, S.Restore(bytes, l => true,
                a => Math.Abs(a.Bodies[0].X - playerX) < a.Bodies[0].Length / 2, out r));
            Assert.IsEmpty(r.Bays);
            Assert.AreEqual(1, r.ById.Count);
            Assert.AreEqual(S.Status.Missing, S.Restore(null, null, null, out r));
            Assert.IsEmpty(r.ById);
            var xml = System.Text.Encoding.UTF8.GetString(bytes);
            var unknown = System.Text.Encoding.UTF8.GetBytes(xml.Replace("<Version>1</Version>", "<Version>2</Version>"));
            Assert.AreEqual(S.Status.Invalid, S.Restore(unknown, null, null, out r));
            Assert.IsEmpty(r.ById);
            Array.Resize(ref bytes, bytes.Length / 2);
            Assert.AreEqual(S.Status.Invalid, S.Restore(bytes, null, null, out r));
            Assert.IsEmpty(r.ById);
        }

        [Test]
        public void ClaimsAreAtomicAndDuplicateIdsRejected()
        {
            var s = Sample();
            s.Agents[0].Zones = new[] { "other", "pair" };
            Assert.AreEqual(S.Status.Loaded, S.Restore(s.Encode(), l => true, a => false, out var r));
            Assert.IsEmpty(r.Bays);
            Assert.AreEqual(1, r.Zones.Count);
            Assert.IsTrue(r.ById.ContainsKey(0));
            s.Agents[0].Id = 0;
            Assert.Throws<System.IO.InvalidDataException>(() => s.Encode());
            s.Agents[0].Id = 2;
            s.Agents[1].Speed = double.NaN;
            Assert.Throws<System.IO.InvalidDataException>(() => s.Encode());
        }

        static TrafficBus Park(RouteGraph graph, long parkedAt)
        {
            var p = TrafficProfiles.RegionalBus;
            var bay = new TrafficBay(p.Length + 1, p.Width + 1, 1);
            var driver = new FollowingController(FollowingController.Clearance, p.Length)[0];
            Assert.IsTrue(TrafficRoute.TryFind(graph, 1, 0, 1, p, out var leg));
            var bus = new TrafficBus(driver, new TrafficBus.Stop(leg, bay, Dwell));
            Assert.IsTrue(bus.TryRequest(leg, 0, out var request));
            Assert.AreSame(driver, bay.Resolve(new[] { request }));
            bus.ApplyGrant();
            Assert.IsTrue(bus.Park(parkedAt));
            return bus;
        }

        static void Advance(TrafficPass pass, long tick)
        {
            float front = 20 + 25 * tick * Dt, rear = 68 + 15 * tick * Dt;
            var car = new PassVehicle(pass.LeftFraction > 0.5f ? 0 : 1, front - TrafficProfiles.Car.Length, front, 25);
            var rig = new PassVehicle(1, rear, rear + TrafficProfiles.Truck.Length, 15);
            pass.Step(0, car, rig, Array.Empty<PassVehicle>(), 400, Dt);
        }

        // The public pass API has no timer setter. Replay just the known, clear approach
        // of this fixture from the saved duration. This is not a general traffic adapter.
        public static string Compare(RouteGraph graph)
        {
            graph.EdgeFlags[0] = RouteGraph.FlagOneway;
            graph.BuildLaneIndex(new[] { new[] { RouteGraph.LaneThrough, RouteGraph.LaneThrough } }, null);
            TrafficPass NewPass() => new TrafficPass(graph, 0, new TrafficLane.Section(8, 0));
            var original = NewPass();
            var s = Sample();
            for (int i = 0; i < s.Tick; i++) Advance(original, i);
            var bus = Park(graph, s.Agents[0].ParkedAt);
            bus.Step(s.Tick, false);
            Assert.AreEqual(TrafficPass.Phase.MovingLeft, original.State);
            Assert.AreEqual(TrafficBus.Phase.Dwelling, bus.State);
            s.Agents[1].Pass = original.State;
            s.Agents[0].Bus = bus.State;
            Assert.AreEqual(S.Status.Loaded, S.Restore(s.Encode(), l => l.Revision == 1, a => false, out var r));
            var car = r.ById[r.Zones[("A", "pair")]];
            var savedBus = r.ById[r.Bays[("A", "stop")]];
            var resumed = NewPass();
            int steps = 1 + (int)((car.SignalSeconds + car.ShiftSeconds) / r.State.StepSeconds);
            for (int i = 0; i < steps; i++) Advance(resumed, i);
            var restoredBus = Park(graph, savedBus.ParkedAt);
            Assert.AreEqual(car.Pass, resumed.State);
            Assert.AreEqual(savedBus.Bus, restoredBus.State);
            string trace = $"TrafficSnapshotTests seed={r.State.Seed} tick={r.State.Tick} {car.Pass}/{savedBus.Bus}";
            for (long t = r.State.Tick; t < r.State.Tick + 10; t++)
            {
                Advance(original, t);
                Advance(resumed, t);
                bus.Step(t + 1, t >= 10);
                restoredBus.Step(t + 1, t >= 10);
                Assert.AreEqual(original.State, resumed.State);
                Assert.AreEqual(original.Brake, resumed.Brake);
                Assert.AreEqual(original.LeftFraction, resumed.LeftFraction);
                Assert.AreEqual(bus.State, restoredBus.State);
                trace += $" {t+1}={resumed.State}/{restoredBus.State}";
            }
            Assert.AreEqual(TrafficPass.Phase.Passing, resumed.State);
            Assert.AreEqual(TrafficBus.Phase.Returning, restoredBus.State);
            return trace + " PASS";
        }

#if UNITY_5_3_OR_NEWER
        TrafficFixture scene;

        [UnityTest]
        public System.Collections.IEnumerator ResumeDuringPassAndDwell()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Straight, Seed);
            UnityEngine.Debug.Log(Compare(scene.Graph));
            yield return null;
        }

        [UnityTearDown]
        public System.Collections.IEnumerator Close()
        {
            if (scene != null) yield return scene.Close();
            scene = null;
        }
#endif
    }
}
