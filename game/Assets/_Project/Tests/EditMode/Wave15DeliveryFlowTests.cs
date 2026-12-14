using System;
using Game.Gameplay;
using NUnit.Framework;
using Signal = Game.Gameplay.DeliveryFlow.Event;
using Stage = Game.Gameplay.DeliveryFlow.Stage;

namespace Game.Tests.EditMode
{
    public sealed class Wave15DeliveryFlowTests
    {
        // WORKING_VALUE: synthetic deliveries and event sequences.
        static readonly Guid Id = new Guid("32151fb9-e847-4cdf-9d4e-4d55bd00fbab");
        const string Definition = "WORKING_VALUE";
        DeliveryFlow flow;

        [SetUp]
        public void Accept() => flow = new DeliveryFlow(Id, Definition);

        [Test]
        public void EachStepAdvancesOnceAndUnloadIsFinal()
        {
            Assert.That(flow.Current, Is.EqualTo(Stage.AwaitingCoupling));
            Step(0, Signal.Coupled, Stage.Driving);
            Step(2, Signal.DockReached, Stage.AtDock);
            Step(4, Signal.UnloadConfirmed, Stage.Unloaded);
            Assert.That(flow.TryApply(Id, 6, Signal.Detached), Is.False);
            Assert.That(flow.Current, Is.EqualTo(Stage.Unloaded));
        }

        void Step(long sequence, Signal signal, Stage expected)
        {
            Assert.That(flow.TryApply(Id, sequence, signal), Is.True);
            Assert.That(flow.TryApply(Id, sequence, signal), Is.False);
            Assert.That(flow.TryApply(Id, sequence + 1, signal), Is.False);
            Assert.That(flow.Current, Is.EqualTo(expected));
        }

        [Test]
        public void PrematureDockDoesNotCarryOver()
        {
            Assert.That(flow.TryApply(Id, 0, Signal.DockReached), Is.False);
            Assert.That(flow.TryApply(Id, 1, Signal.UnloadConfirmed), Is.False);
            Step(2, Signal.Coupled, Stage.Driving);
            Assert.That(flow.TryApply(Id, 0, Signal.DockReached), Is.False);
            Assert.That(flow.TryApply(Id, 4, Signal.UnloadConfirmed), Is.False);
            Assert.That(flow.Current, Is.EqualTo(Stage.Driving));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DetachRequiresFreshCouplingAndDock(bool atDock)
        {
            Step(0, Signal.Coupled, Stage.Driving);
            if (atDock) Step(2, Signal.DockReached, Stage.AtDock);
            Step(4, Signal.Detached, Stage.AwaitingCoupling);
            Assert.That(flow.TryApply(Id, 0, Signal.Coupled), Is.False);
            Assert.That(flow.TryApply(Id, 6, Signal.UnloadConfirmed), Is.False);
            Step(7, Signal.Coupled, Stage.Driving);
            Assert.That(flow.TryApply(Id, 4, Signal.Detached), Is.False);
            Assert.That(flow.TryApply(Id, 2, Signal.DockReached), Is.False);
            Assert.That(flow.TryApply(Id, 9, Signal.UnloadConfirmed), Is.False);
            Step(10, Signal.DockReached, Stage.AtDock);
            Step(12, Signal.UnloadConfirmed, Stage.Unloaded);
        }

        [Test]
        public void SameDefinitionDoesNotShareEventsOrSequence()
        {
            var other = new DeliveryFlow(Guid.NewGuid(), Definition);
            Assert.That(other.DefinitionId, Is.EqualTo(flow.DefinitionId));
            Assert.That(flow.DeliveryId, Is.EqualTo(Id));
            Assert.That(flow.TryApply(other.DeliveryId, 10, Signal.Coupled), Is.False);
            Step(0, Signal.Coupled, Stage.Driving);
            Assert.That(other.Current, Is.EqualTo(Stage.AwaitingCoupling));
        }

        [Test]
        public void MissingIdentityIsRejected()
        {
            Assert.Throws<ArgumentException>(() => new DeliveryFlow(Guid.Empty, Definition));
            Assert.Throws<ArgumentException>(() => new DeliveryFlow(Id, " "));
        }
    }
}
