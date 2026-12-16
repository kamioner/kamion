using System.Collections;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Game.Gameplay.Traffic.TrafficPriority;
using Light = Game.Gameplay.Traffic.TrafficPhase.Light;
using Port = Game.Gameplay.Traffic.TrafficConnector.Port;

namespace Game.Tests
{
    public sealed class TrafficPhaseTests
    {
        TrafficFixture scene;
        TrafficPhase phase;
        TrafficConflict zones;
        TrafficPriority priority;
        Approach through, left;

        // WORKING_VALUE: fixture seed, port indices, geometry and tail clearance.
        [SetUp]
        public void Open()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Junction, 10314);
            through = Head(1, 1, 2);
            left = Head(2, 0, 4);
            zones = new TrafficConflict(through.Claim.Path, left.Claim.Path);
            priority = new TrafficPriority(zones, 2);
            phase = new TrafficPhase();
            phase.Register(through.Claim.Path);
            phase.Register(left.Claim.Path, Sign.Stop);
        }

        Approach Head(int id, int lane, int exit)
        {
            Port At(int d, int index) => new Port(d, index, 0, new TrafficLane.Section(d < 2 ? 12 : 8, 0));
            Assert.IsTrue(TrafficConnector.TryCreate(scene.Graph, At(0, lane), At(exit, 0),
                10, TrafficProfiles.Car, new Rect(-30, -30, 60, 60), out var path));
            float length = TrafficProfiles.Car.Length;
            return new Approach(new TrafficConflict.Request(id, path, length) { FreeExit = length },
                Inlet.West, Sign.Unknown);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (scene != null) yield return scene.Close();
        }

        void Resolve(params Approach[] heads)
        {
            priority.Resolve(heads);
            foreach (var h in heads)
                Debug.Log($"TrafficPhaseTests seed={scene.Seed} {TestContext.CurrentContext.Test.Name} " +
                    $"id={h.Claim.Id} failed={phase.Failed} allowed={h.SignalAllows} " +
                    $"free={h.Claim.FreeExit} result={h.State} active={zones.Active}");
        }

        [Test]
        public void SameInletIndependentSignalsAndBlockedGreenExit()
        {
            phase.Set(through.Claim.Path, Light.Red);
            phase.Set(left.Claim.Path, Light.Green);
            left.Claim.FreeExit = 0;
            phase.Apply(through);
            phase.Apply(left);
            Resolve(through, left);
            Assert.AreEqual(Decision.Blocked, through.State);
            Assert.AreEqual(Decision.Blocked, left.State);
            Assert.AreEqual(0, zones.Active);
            left.Claim.FreeExit = left.Claim.Length;
            phase.Apply(through);
            phase.Apply(left);
            Resolve(through, left);
            Assert.AreEqual(Decision.Blocked, through.State);
            Assert.AreEqual(Decision.Granted, left.State);
        }

        [Test]
        public void FailureClosesUnsignedEntryButOwnerClearsTail()
        {
            phase.Set(through.Claim.Path, Light.Green);
            phase.Apply(through);
            Resolve(through);
            Assert.AreEqual(Decision.Granted, through.State);
            phase.Failed = true;
            var next = new Approach(new TrafficConflict.Request(3, through.Claim.Path,
                through.Claim.Length) { FreeExit = through.Claim.Length }, Inlet.West, Sign.Main);
            phase.Apply(next);
            Resolve(next);
            Assert.AreEqual(Decision.UnknownControl, next.State);
            Assert.IsFalse(zones.Release(through.Claim.Id, 0));
            Assert.AreEqual(1, zones.Active);
            Assert.IsTrue(zones.Release(through.Claim.Id, 1));
            phase.Apply(next);
            Resolve(next);
            Assert.AreEqual(Decision.UnknownControl, next.State);
            Assert.AreEqual(0, zones.Active);
            phase.Failed = false;
            phase.Apply(next);
            Resolve(next);
            Assert.AreEqual(Decision.Granted, next.State);
        }

        [Test]
        public void FailureUsesExplicitStopEvenOnGreen()
        {
            phase.Set(left.Claim.Path, Light.Green);
            phase.Failed = true;
            phase.Apply(left);
            Resolve(left);
            Assert.AreEqual(Decision.MustStop, left.State);
            phase.Apply(left);
            left.ObserveAtLine(0);
            Resolve(left);
            Assert.AreEqual(Decision.Granted, left.State);
        }

        [Test]
        public void YellowOnlyAllowsUnavoidableEntryWithSpace()
        {
            phase.Set(through.Claim.Path, Light.Yellow);
            phase.Apply(through, canStopSafely: true);
            Resolve(through);
            Assert.AreEqual(Decision.Blocked, through.State);
            through.Claim.FreeExit = 0;
            phase.Apply(through, canStopSafely: false);
            Resolve(through);
            Assert.AreEqual(Decision.Blocked, through.State);
            through.Claim.FreeExit = through.Claim.Length;
            phase.Apply(through, canStopSafely: false);
            Resolve(through);
            Assert.AreEqual(Decision.Granted, through.State);
        }
    }
}
