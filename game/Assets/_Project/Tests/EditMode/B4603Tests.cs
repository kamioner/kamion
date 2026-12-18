using System;
using Game.Gameplay;
using NUnit.Framework;
using Rack = Game.Gameplay.WindowRackDepth;
using Window = Game.Gameplay.WindowRackDepth.Window;

namespace Game.Tests
{
    // All scenario dimensions are WORKING_VALUE, in mm.
    public sealed class B4603Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Window[] Empty = Array.Empty<Window>();

        [Test]
        public void EmptySideFitsExactlyWithoutOuterSpacers()
        {
            var result = Rack.Evaluate(Pallets, 100, 10, Empty,
                new[] { new Window("a", 50), new Window("A", 40) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var plan = result.LoadingPlan.Value;
            Assert.AreEqual(2, plan.AddedCount);
            Assert.AreEqual(0, plan.FreeMm);
            Assert.IsNull(plan.FirstRejected);
        }

        [Test]
        public void CountsExistingGapAndBoundaryWithoutSkippingOrReordering()
        {
            var loaded = new[] { new Window("L", 30), new Window("K", 40) };
            var queue = new[] { new Window("Z", 20), new Window("B", 11), new Window("A", 5) };
            var plan = Rack.Evaluate(Pallets, 130, 10, loaded, queue).LoadingPlan.Value;
            Assert.AreEqual(1, plan.AddedCount);
            Assert.AreEqual(20, plan.FreeMm);
            Assert.AreEqual(new Window("B", 11), plan.FirstRejected.Value);
            Assert.AreEqual(new Window("L", 30), loaded[0]);
            Assert.AreEqual(new Window("K", 40), loaded[1]);
            Assert.AreEqual(new Window("Z", 20), queue[0]);
            Assert.AreEqual(new Window("B", 11), queue[1]);
            Assert.AreEqual(new Window("A", 5), queue[2]);
        }

        [Test]
        public void EmptyQueueLeavesAllSpace()
        {
            var plan = Rack.Evaluate(Pallets, 50, 20, Empty, Empty).LoadingPlan.Value;
            Assert.AreEqual(0, plan.AddedCount);
            Assert.AreEqual(50, plan.FreeMm);
            Assert.IsNull(plan.FirstRejected);
        }

        [Test]
        public void LargeSpacerCannotWrapIntoFreeSpace()
        {
            var plan = Rack.Evaluate(Pallets, int.MaxValue, int.MaxValue,
                new[] { new Window("L", 1) }, new[] { new Window("Q", 1) }).LoadingPlan.Value;
            Assert.AreEqual(0, plan.AddedCount);
            Assert.AreEqual(int.MaxValue - 1, plan.FreeMm);
            Assert.AreEqual("Q", plan.FirstRejected.Value.Id);
        }

        [Test]
        public void ExistingOverloadHasNoPlan()
        {
            var result = Rack.Evaluate(Pallets, int.MaxValue, 0,
                new[] { new Window("L", int.MaxValue), new Window("K", 1) }, Empty);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsNull(result.LoadingPlan);
        }

        [Test]
        public void MissingDeclarationBypassesCalculation()
        {
            var result = Rack.Evaluate(null, 0, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.LoadingPlan);
        }

        [Test]
        public void ExplicitlyMissingPalletsBypassesCalculation()
        {
            var result = Rack.Evaluate(CargoFit.Feature.None, 0, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.LoadingPlan);
        }

        [Test]
        public void RejectsInvalidDimensionsAndMissingLists()
        {
            Assert.Throws<ArgumentNullException>(() => Rack.Evaluate(Pallets, 1, 0, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Rack.Evaluate(Pallets, 1, 0, Empty, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Rack.Evaluate(Pallets, 0, 0, Empty, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Rack.Evaluate(Pallets, 1, -1, Empty, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Rack.Evaluate(Pallets, 1, 0, new[] { new Window("X", 0) }, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Rack.Evaluate(Pallets, 1, 0, Empty, new[] { new Window("X", -1) }));
        }

        [Test]
        public void RejectsBlankAndDuplicateIdsEvenAfterBlockedHead()
        {
            var loaded = new[] { new Window("L", 1) };
            Assert.Throws<ArgumentException>(() =>
                Rack.Evaluate(Pallets, 1, 0, loaded, new[] { new Window(" ", 1) }));
            Assert.Throws<ArgumentException>(() =>
                Rack.Evaluate(Pallets, 1, 0, loaded, new[] { new Window("X", 2), new Window("L", 1) }));
            Assert.Throws<ArgumentException>(() =>
                Rack.Evaluate(Pallets, 1, 0, Empty, new[] { new Window("X", 2), new Window("X", 1) }));
        }
    }
}
