using System.Collections;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Game.Gameplay.Traffic.TrafficPriority;
using Port = Game.Gameplay.Traffic.TrafficConnector.Port;
using Option = Game.Gameplay.Traffic.TrafficCircle.Option;

namespace Game.Tests
{
    public sealed class TrafficCircleTests
    {
        // WORKING_VALUE: seed, synthetic sections, setback and gap samples.
        TrafficFixture scene;

        [SetUp]
        public void Open()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Roundabout, 10313);
            var forward = new byte[8][];
            var reverse = new byte[8][];
            for (int i = 0; i < 8; i++)
            {
                forward[i] = new byte[2];
                if (i >= 4) reverse[i] = new byte[1];
            }
            scene.Graph.BuildLaneIndex(forward, reverse);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (scene != null) yield return scene.Close();
        }

        Approach Path(int id, int from, int lane, int to, int target)
        {
            Port At(int d, int index) => new Port(d, index, 0,
                new TrafficLane.Section(d < 8 ? 8 : 12, 0));
            Assert.IsTrue(TrafficConnector.TryCreate(scene.Graph, At(from, lane), At(to, target),
                10, TrafficProfiles.Car, new Rect(-90, -90, 180, 180), out var path), $"{from}->{to}");
            float length = TrafficProfiles.Car.Length;
            return new Approach(new TrafficConflict.Request(id, path, length) { FreeExit = length },
                from == 8 ? Inlet.East : Inlet.South, from == 8 ? Sign.Yield : Sign.Main);
        }

        void Step(TrafficCircle circle, params Approach[] heads)
        {
            scene.Step();
            circle.Resolve(heads);
            foreach (var head in heads)
            {
                var path = head.Claim.Path;
                Debug.Log($"TrafficCircleTests seed={scene.Seed} {TestContext.CurrentContext.Test.Name} " +
                    $"tick={scene.Tick} id={head.Claim.Id} from={path.From.Directed}/{path.From.Lane} " +
                    $"to={path.To.Directed}/{path.To.Lane} result={head.State}");
            }
        }

        [Test]
        public void RingFirstThenEntryAfterTailClears()
        {
            var inner = Path(1, 8, 0, 0, 0);
            var entry = Path(1, 8, 1, 0, 1);
            var ring = Path(2, 6, 1, 0, 1);
            var zones = new TrafficConflict(inner.Claim.Path, entry.Claim.Path, ring.Claim.Path);
            var circle = new TrafficCircle(scene.Graph, zones, 2);
            var options = new[] { new Option(inner, -1), new Option(entry, 0) };
            Assert.AreSame(entry, circle.Choose(8, 0, false, options));
            Assert.AreSame(ring, circle.Choose(6, 1, false, new[] { new Option(ring, 0) }));
            Step(circle, entry, ring);
            Assert.AreEqual(Decision.Granted, ring.State);
            Assert.AreEqual(Decision.Yield, entry.State);
            Assert.IsFalse(zones.Release(2, 0));
            Step(circle, entry);
            Assert.AreEqual(Decision.Blocked, entry.State);
            Assert.IsTrue(zones.Release(2, 1));
            Step(circle, entry);
            Assert.AreEqual(Decision.Granted, entry.State);
        }

        [Test]
        public void BlockedExitKeepsLaneUntilNextLegalExit()
        {
            var exit = Path(1, 0, 1, 11, 0);
            var stay = Path(1, 0, 1, 2, 1);
            var next = Path(1, 2, 1, 13, 0);
            var zones = new TrafficConflict(exit.Claim.Path, stay.Claim.Path, next.Claim.Path);
            var circle = new TrafficCircle(scene.Graph, zones, 1);
            var choices = new[] { new Option(stay, 0), new Option(exit, 0) };
            Assert.AreSame(stay, circle.Choose(0, 1, false, choices));
            Assert.AreSame(exit, circle.Choose(0, 1, true, choices));
            exit.Claim.FreeExit = exit.Claim.Length - 1;
            var selected = circle.Choose(0, 1, true, choices);
            Assert.AreSame(stay, selected);
            Step(circle, selected);
            Assert.AreEqual(Decision.Granted, selected.State);
            Assert.IsTrue(zones.Release(1, 1));
            selected = circle.Choose(2, 1, true, new[] { new Option(exit, 0), new Option(next, 0) });
            Assert.AreSame(next, selected);
            Step(circle, selected);
            Assert.AreEqual(Decision.Granted, selected.State);
        }

        [Test]
        public void InnerLaneCannotCutAcrossOuterLane()
        {
            var cut = Path(1, 0, 0, 11, 0);
            var stay = Path(1, 0, 0, 2, 0);
            var circle = new TrafficCircle(scene.Graph, new TrafficConflict(cut.Claim.Path, stay.Claim.Path), 1);
            var choices = new[] { new Option(cut, 0), new Option(stay, 0) };
            Assert.AreSame(stay, circle.Choose(0, 0, true, choices));
            Step(circle, stay);
            Assert.AreEqual(Decision.Granted, stay.State);
            stay.Claim.FreeExit = 0;
            Assert.IsNull(circle.Choose(0, 0, true, choices));
        }
    }
}
