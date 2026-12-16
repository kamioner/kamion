using System;
using Game.Gameplay;
using NUnit.Framework;
using Action = Game.Gameplay.DeliveryFlow.Event;
using Stage = Game.Gameplay.DeliveryFlow.Stage;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;
using Result = Game.Gameplay.DockRetry.Result;
using Gate = Game.Gameplay.UnloadGate.Result;

namespace Game.Tests.EditMode
{
    public class Wave26B703Tests
    {
        // WORKING_VALUE: synthetic dimensions, poses, tolerance and event sequences.
        static readonly Footprint Dock = new Footprint(0, 0, 0, 4, 14);
        static readonly Footprint Aligned = new Footprint(0, 0, 0, 2, 12);
        Guid id;
        DeliveryFlow flow;

        [SetUp]
        public void AcceptOnce()
        {
            id = Guid.NewGuid();
            flow = new DeliveryFlow(id, "B-703");
            Assert.IsTrue(flow.TryApply(id, 0, Action.Coupled));
        }

        Result Attempt(long sequence, Action action, Footprint trailer, Gate expected = Gate.Ready,
            bool matches = true, bool stopped = true, bool brake = true)
        {
            var result = DockRetry.Apply(flow, id, sequence, action, matches, Dock, trailer,
                0, stopped, brake, out var gate);
            Assert.AreEqual(expected, gate);
            Assert.AreEqual(id, flow.DeliveryId);
            return result;
        }

        [Test]
        public void CorrectAngleLeaveAndReturnWithoutAcceptingAgain()
        {
            var skewed = new Footprint(0, 0, Math.PI / 4, 2, 12);
            Assert.AreEqual(Result.ApproachBlocked, Attempt(1, Action.DockReached, skewed, Gate.OutsideEnvelope));
            Assert.AreEqual(Stage.Driving, flow.Current);
            Assert.AreEqual(Result.DockReached, Attempt(2, Action.DockReached, Aligned));
            Assert.AreEqual(Stage.AtDock, flow.Current);

            var away = new Footprint(0, 20, 0, 2, 12);
            Assert.AreEqual(Result.ConditionsLost, Attempt(3, Action.UnloadConfirmed, away, Gate.OutsideEnvelope));
            Assert.AreEqual(Stage.AtDock, flow.Current);
            Assert.AreEqual(Result.Unloaded, Attempt(4, Action.UnloadConfirmed, Aligned));
            Assert.AreEqual(Result.Rejected, Attempt(4, Action.UnloadConfirmed, Aligned));
            Assert.AreEqual(Result.Rejected, Attempt(5, Action.UnloadConfirmed, Aligned));
            Assert.AreEqual(Stage.Unloaded, flow.Current);
        }

        [TestCase(false, true, true, Gate.WrongDock)]
        [TestCase(true, false, true, Gate.Moving)]
        [TestCase(true, true, false, Gate.ParkingBrakeReleased)]
        public void RecheckBothActions(bool matches, bool stopped, bool brake, Gate reason)
        {
            Assert.AreEqual(Result.ApproachBlocked,
                Attempt(1, Action.DockReached, Aligned, reason, matches, stopped, brake));
            Assert.AreEqual(Stage.Driving, flow.Current);
            Assert.AreEqual(Result.DockReached, Attempt(2, Action.DockReached, Aligned));
            Assert.AreEqual(Result.ConditionsLost,
                Attempt(3, Action.UnloadConfirmed, Aligned, reason, matches, stopped, brake));
            Assert.AreEqual(Stage.AtDock, flow.Current);
            Assert.AreEqual(Result.Unloaded, Attempt(4, Action.UnloadConfirmed, Aligned));
        }

        [Test]
        public void RejectForeignStaleAndUnexpectedEvents()
        {
            Assert.AreEqual(Result.Rejected, Attempt(1, Action.UnloadConfirmed, Aligned));
            Assert.AreEqual(Result.DockReached, Attempt(2, Action.DockReached, Aligned));
            Assert.AreEqual(Result.Rejected, Attempt(2, Action.UnloadConfirmed, Aligned));
            Assert.AreEqual(Result.Rejected, Attempt(3, Action.DockReached, Aligned));
            Assert.AreEqual(Result.Rejected, Attempt(4, Action.Detached, Aligned));
            Assert.AreEqual(Result.Rejected, DockRetry.Apply(flow, Guid.NewGuid(), 5,
                Action.UnloadConfirmed, true, Dock, Aligned, 0, true, true, out _));
            Assert.AreEqual(Stage.AtDock, flow.Current);
        }
    }
}
