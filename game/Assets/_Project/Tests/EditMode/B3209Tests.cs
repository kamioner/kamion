using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StageTourLift;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B3209Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void KeepsQueueOrderAndRespectsBothLimits()
        {
            var queue = new[] { ("Z", 6), ("A", 4), ("D", 1), ("B", 1), ("E", 3), ("C", 8) };
            var original = queue.Clone();
            var plan = Plan(Pallets, queue, 10, 2, 3);
            Assert.AreEqual(Status.Success, plan.Outcome);
            Assert.AreEqual(12, plan.TotalMinutes);
            Assert.AreEqual(4, plan.Groups.Count);
            CollectionAssert.AreEqual(new[] { "Z", "A" }, plan.Groups[0]);
            CollectionAssert.AreEqual(new[] { "D", "B" }, plan.Groups[1]);
            CollectionAssert.AreEqual(new[] { "E" }, plan.Groups[2]);
            CollectionAssert.AreEqual(new[] { "C" }, plan.Groups[3]);
            CollectionAssert.AreEqual(original, queue);
        }

        [Test]
        public void ChecksDeclarationBeforeQueue()
        {
            Assert.AreEqual(Status.Unknown, Plan(null, null, 10, 2, 3).Outcome);
            Assert.AreEqual(Status.Incompatible, Plan(CargoFit.Feature.None, null, 10, 2, 3).Outcome);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, null, 10, 2, 3).Outcome);
        }

        [Test]
        public void OverweightCancelsWholePlan()
        {
            var plan = Plan(Pallets, new[] { ("A", 10), ("B", 11) }, 10, 1, 3);
            Assert.AreEqual(Status.Infeasible, plan.Outcome);
            Assert.IsEmpty(plan.Groups);
            Assert.AreEqual(0, plan.TotalMinutes);
        }

        [Test]
        public void RejectsInvalidDataAndTimeOverflow()
        {
            var queue = new[] { ("A", int.MaxValue), ("B", 1) };
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, new[] { (" ", 1) }, 10, 2, 3).Outcome);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, new[] { ("B", -1) }, 10, 2, 3).Outcome);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, queue, 0, 2, 3).Outcome);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, queue, 10, 0, 3).Outcome);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, queue, 10, 2, -1).Outcome);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, queue, int.MaxValue, 2, int.MaxValue).Outcome);
            Assert.AreEqual(2, Plan(Pallets, queue, int.MaxValue, 2, 1).Groups.Count);
        }

        [Test]
        public void EmptyQueueNeedsNoCycles()
        {
            var plan = Plan(Pallets, System.Array.Empty<(string, int)>(), 10, 2, 3);
            Assert.AreEqual(Status.Success, plan.Outcome);
            Assert.IsEmpty(plan.Groups);
            Assert.AreEqual(0, plan.TotalMinutes);
        }
    }
}
