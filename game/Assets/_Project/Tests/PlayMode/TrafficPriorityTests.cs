using System.Collections;
using System.Collections.Generic;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Game.Gameplay.Traffic.TrafficPriority;
using Port = Game.Gameplay.Traffic.TrafficConnector.Port;

namespace Game.Tests
{
    public sealed class TrafficPriorityTests
    {
        // WORKING_VALUE: fixture seed, junction dimensions, speeds and arrival ticks.
        TrafficFixture scene;
        TrafficConflict zones;
        TrafficPriority priority;
        Approach west, south, east, north, left;

        [SetUp]
        public void Open()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Junction, 10312);
            west = Head(1, Inlet.West, 0, 1, 2);
            south = Head(2, Inlet.South, 7, 0, 4);
            east = Head(3, Inlet.East, 3, 0, 1);
            north = Head(4, Inlet.North, 5, 0, 6);
            left = Head(5, Inlet.West, 0, 0, 4);
            zones = new TrafficConflict(west.Claim.Path, south.Claim.Path, east.Claim.Path,
                north.Claim.Path, left.Claim.Path);
            priority = new TrafficPriority(zones, 4);
        }

        Approach Head(int id, Inlet inlet, int from, int lane, int to)
        {
            Port At(int d, int index) => new Port(d, index, 0, new TrafficLane.Section(d < 2 ? 12 : 8, 0));
            Assert.IsTrue(TrafficConnector.TryCreate(scene.Graph, At(from, lane), At(to, 0),
                10, TrafficProfiles.Car, new Rect(-30, -30, 60, 60), out var path), inlet.ToString());
            float length = TrafficProfiles.Car.Length;
            return new Approach(new TrafficConflict.Request(id, path, length) { FreeExit = length },
                inlet, Sign.Equal);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (scene != null) yield return scene.Close();
        }

        void Step(params Approach[] heads)
        {
            priority.Resolve(heads);
            foreach (var h in heads)
                Debug.Log($"TrafficPriorityTests seed={scene.Seed} {TestContext.CurrentContext.Test.Name} " +
                    $"id={h.Claim.Id} from={h.From} sign={h.Control} result={h.State}");
        }

        [Test]
        public void RightThenSignsReverseOrder()
        {
            Step(west, south);
            Assert.AreEqual(Decision.Yield, west.State);
            Assert.AreEqual(Decision.Granted, south.State);
            Assert.IsTrue(zones.Release(2, 1));
            west.Control = Sign.Main;
            south.Control = Sign.Yield;
            Step(south, west);
            Assert.AreEqual(Decision.Granted, west.State);
            Assert.AreEqual(Decision.Yield, south.State);
        }

        [Test]
        public void TurningLeftWaitsForOncomingThrough()
        {
            east.Claim.WaitingSince = 1;
            Step(left, east);
            Assert.AreEqual(Decision.Yield, left.State);
            Assert.AreEqual(Decision.Granted, east.State);
        }

        [Test]
        public void StopRequiresZeroAtLineThenWaitsForMain()
        {
            south.Control = Sign.Stop;
            south.ObserveAtLine(0.01f);
            Step(south);
            Assert.AreEqual(Decision.MustStop, south.State);
            Assert.Zero(zones.Active);
            south.ObserveAtLine(0);
            west.Control = Sign.Main;
            Step(south, west);
            Assert.AreEqual(Decision.Yield, south.State);
            Assert.IsTrue(zones.Release(1, 1));
            Step(south);
            Assert.AreEqual(Decision.Granted, south.State);
        }

        [Test]
        public void ClosedApproachesCannotClaim()
        {
            west.Control = Sign.Unknown;
            south.SignalAllows = false;
            east.Claim.FreeExit = 0;
            Step(west, south, east);
            Assert.AreEqual(Decision.UnknownControl, west.State);
            Assert.AreEqual(Decision.Blocked, south.State);
            Assert.AreEqual(Decision.Blocked, east.State);
            Assert.Zero(zones.Active);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CycleDrainsByAgeThenId(bool reverse)
        {
            var queue = new List<Approach> { west, south, east, north };
            if (reverse) queue.Reverse();
            west.Claim.WaitingSince = 1;
            for (int tick = 0; tick < 4 && queue.Count > 0; tick++)
            {
                Step(queue.ToArray());
                if (tick == 0)
                {
                    Assert.AreEqual(1, zones.Active);
                    Assert.AreEqual(Decision.Granted, south.State);
                }
                Assert.Positive(zones.Active);
                foreach (var h in queue)
                    if (h.State == Decision.Granted) Assert.IsTrue(zones.Release(h.Claim.Id, 1));
                queue.RemoveAll(h => h.State == Decision.Granted);
            }
            Assert.IsEmpty(queue);
            Assert.Zero(zones.Active);
        }
    }
}
