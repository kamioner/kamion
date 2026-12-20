using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PaneRescuePatch;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: wszystkie wymiary prób w mm.
    public class B7903Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Piece[] Empty = Array.Empty<Piece>();

        [Test]
        public void UsesNarrowestSufficientCoverEvenWhenWiderOneRemains()
        {
            var run = Assign(Pallets | CargoFit.Feature.Refrigeration, 900,
                new[] { new Piece("a", 400), new Piece("b", 600) },
                new[] { new Piece("x", 700), new Piece("y", 610), new Piece("z", 400) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            Assert.AreEqual(2, run.Result.Matches.Count);
            Assert.AreEqual("b", run.Result.Matches[0].Opening.Id);
            Assert.AreEqual("y", run.Result.Matches[0].Cover.Id);
            Assert.AreEqual("z", run.Result.Matches[1].Cover.Id);
            Assert.IsEmpty(run.Result.Uncovered);
        }

        [Test]
        public void LargeShortageDoesNotBlockSmallerOpenings()
        {
            var plan = Assign(Pallets, 900,
                new[] { new Piece("a", 500), new Piece("b", 700), new Piece("c", 800) },
                new[] { new Piece("x", 800), new Piece("y", 699) }).Result;
            Assert.AreEqual(2, plan.Matches.Count);
            Assert.AreEqual("c", plan.Matches[0].Opening.Id);
            Assert.AreEqual("x", plan.Matches[0].Cover.Id);
            Assert.AreEqual("a", plan.Matches[1].Opening.Id);
            Assert.AreEqual("y", plan.Matches[1].Cover.Id);
            Assert.AreEqual(1, plan.Uncovered.Count);
            Assert.AreEqual("b", plan.Uncovered[0].Id);
        }

        [Test]
        public void EqualWidthsUseOrdinalIdsWithoutMutatingInputs()
        {
            var holes = new[] { new Piece("a", 500), new Piece("Z", 500), new Piece("b", 500) };
            var stock = new[] { new Piece("B", 500), new Piece("z", 500) };
            var first = Assign(Pallets, 900, holes, stock).Result;
            var again = Assign(Pallets, 900, holes, stock).Result;
            Assert.AreEqual("Z", first.Matches[0].Opening.Id);
            Assert.AreEqual("B", first.Matches[0].Cover.Id);
            Assert.AreEqual("z", first.Matches[1].Cover.Id);
            Assert.AreEqual("b", first.Uncovered[0].Id);
            CollectionAssert.AreEqual(first.Matches, again.Matches);
            CollectionAssert.AreEqual(first.Uncovered, again.Uncovered);
            Assert.AreEqual("a", holes[0].Id);
            Assert.AreEqual("B", stock[0].Id);
        }

        [Test]
        public void EmptyStockReportsAllInPriorityOrder()
        {
            var plan = Assign(Pallets, 1,
                new[] { new Piece("a", 1), new Piece("b", int.MaxValue) }, Empty).Result;
            Assert.IsEmpty(plan.Matches);
            Assert.AreEqual(2, plan.Uncovered.Count);
            Assert.AreEqual("b", plan.Uncovered[0].Id);
            Assert.AreEqual("a", plan.Uncovered[1].Id);
        }

        [Test]
        public void MaximumDimensionsAndEmptyDemand()
        {
            var pieces = new[] { new Piece("x", int.MaxValue) };
            Assert.AreEqual(1, Assign(Pallets, int.MaxValue, pieces, pieces).Result.Matches.Count);
            var plan = Assign(Pallets, 1, Empty, pieces).Result;
            Assert.IsEmpty(plan.Matches);
            Assert.IsEmpty(plan.Uncovered);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Assign(null, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var invalid = Assign((CargoFit.Feature)(-1), 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Result);
            var blocked = Assign(CargoFit.Feature.None, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsInvalidDefinitionsEvenWhenUnused()
        {
            var duplicates = new[] { new Piece("a", 1), new Piece("a", 2) };
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, 1, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, 1, Empty, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, 1, duplicates, Empty));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, 1, Empty, duplicates));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, 1, new[] { default(Piece) }, Empty));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, 1, Empty, new[] { new Piece(" ", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, 0, Empty, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Assign(Pallets, 1, new[] { new Piece("a", 0) }, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Assign(Pallets, 1, Empty, new[] { new Piece("b", int.MinValue) }));
        }
    }
}
