using System.Collections;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class TrafficBusTests
    {
        TrafficFixture scene;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene != null) yield return scene.Close();
        }

        [UnityTest]
        public IEnumerator RegionalLoop()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Roundabout, 109);
            RunLoop();
            yield return null;
        }

        void RunLoop()
        {
            // WORKING_VALUE: synthetic dwell in ticks and bay margin in metres.
            const int dwell = 3;
            const double margin = 1;
            var profile = TrafficProfiles.RegionalBus;
            TrafficBay Bay() => new TrafficBay(profile.Length + margin, profile.Width + margin, margin);
            var first = Bay();
            var second = Bay();
            var drivers = new FollowingController(FollowingController.Clearance, profile.Length, profile.Length);
            var other = drivers[1];
            other.WantsExit = true;
            Assert.AreSame(other, second.Resolve(new[] { (other, (double)profile.Width) }));
            Assert.IsTrue(second.Enter(other));

            int start = new System.Random(scene.Seed).Next(4);
            int opposite = (start + 2) % 4;
            Assert.IsTrue(TrafficRoute.TryFind(scene.Graph, 1, start, opposite, profile, out var a));
            Assert.IsTrue(TrafficRoute.TryFind(scene.Graph, 1, opposite, start, profile, out var b));
            var bus = new TrafficBus(drivers[0], new TrafficBus.Stop(a, first, dwell),
                new TrafficBus.Stop(b, second, dwell));
            Assert.IsFalse(bus.TryRequest(b, b.Directed.Count - 1, out _));
            Assert.IsFalse(bus.TryRequest(a, 0, out _));
            Assert.IsTrue(bus.TryRequest(a, a.Directed.Count - 1, out var request));
            Assert.AreSame(drivers[0], first.Resolve(new[] { request }));
            bus.ApplyGrant();
            scene.Step();
            Assert.IsTrue(bus.Park(scene.Tick));
            scene.Paused = true;
            for (int i = 0; i < dwell; i++) scene.Step();
            bus.Step(scene.Tick, true);
            Assert.AreEqual(TrafficBus.Phase.Dwelling, bus.State);
            scene.Paused = false;
            for (int i = 1; i < dwell; i++)
            {
                scene.Step();
                bus.Step(scene.Tick, true);
                Assert.AreEqual(TrafficBus.Phase.Dwelling, bus.State);
            }
            scene.Step();
            bus.Step(scene.Tick, false);
            Assert.AreEqual(TrafficBus.Phase.WaitingForGap, bus.State);
            Assert.IsFalse(bus.RearCleared());
            Assert.IsTrue(first.Parked);
            scene.Step();
            bus.Step(scene.Tick, true);
            Assert.AreEqual(TrafficBus.Phase.Returning, bus.State);
            Assert.AreSame(drivers[0], first.Owner);
            Assert.IsTrue(bus.RearCleared());
            Assert.IsNull(first.Owner);
            Assert.AreEqual(1, bus.Served);

            scene.Step();
            Assert.IsTrue(bus.TryRequest(b, b.Directed.Count - 1, out request));
            Assert.IsNull(second.Resolve(new[] { request }));
            bus.ApplyGrant();
            Assert.AreSame(other, second.Owner);
            Assert.IsFalse(drivers[0].WantsExit);
            Assert.AreEqual(TrafficBus.Phase.Driving, bus.State);
            Assert.AreEqual(1, bus.Skipped);
            Assert.AreEqual(1, bus.LastSkippedIndex);
            Assert.AreSame(a, bus.Next.Leg);
            Assert.IsFalse(bus.TryRequest(b, b.Directed.Count - 1, out _));
            Assert.IsTrue(second.Exit(other));
            Debug.Log($"TrafficBusTests seed={scene.Seed} start={start} dwellTicks={dwell} " +
                $"gap=blocked->clear served={bus.Served} skipped={bus.Skipped} " +
                $"skippedIndex={bus.LastSkippedIndex} next={bus.NextIndex} state={bus.State} PASS");
        }
    }
}
