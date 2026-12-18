using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PipeCaseMass;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample masses and limits in grams.
    public sealed class B5404Tests
    {
        private const Feature Pallets = Feature.Pallets;
        private static readonly Piece[] Pieces = { new Piece("A", 30), new Piece("Z", 50), new Piece("a", 10) };
        private static readonly string[] Empty = Array.Empty<string>();

        [Test]
        public void UniquePiecesAreCountedOnceAndInputsStayIntact()
        {
            var order = new[] { "Z", "Z", "a" };
            var definitions = (Piece[])Pieces.Clone();
            var trip = Check(Pallets | Feature.Refrigeration, 100, 20, 200, definitions, order);
            Assert.AreEqual(Verdict.Compatible, trip.Status);
            var mass = trip.Mass.Value;
            Assert.AreEqual(180L, mass.GrossGrams);
            Assert.AreEqual(20L, mass.RemainingGrams);
            Assert.IsTrue(mass.Fits);
            Assert.AreEqual(Stage.None, mass.FirstExcess);
            Assert.IsNull(mass.FirstExcessId);
            Assert.AreEqual(mass, Check(Pallets, 100, 20, 200, definitions, order).Mass.Value);
            CollectionAssert.AreEqual(new[] { "Z", "Z", "a" }, order);
            CollectionAssert.AreEqual(Pieces, definitions);
        }

        [Test]
        public void ExactLimitFits()
        {
            var mass = Check(Pallets, 100, 20, 150, Pieces, new[] { "A" }).Mass.Value;
            Assert.AreEqual(0L, mass.RemainingGrams);
            Assert.IsTrue(mass.Fits);
            Assert.AreEqual(Stage.None, mass.FirstExcess);
        }

        [Test]
        public void FirstExcessFollowsPackingOrderAndTotalIncludesLaterPieces()
        {
            var mass = Check(Pallets, 100, 20, 130, Pieces, new[] { "a", "a", "Z", "A" }).Mass.Value;
            Assert.AreEqual(Stage.Piece, mass.FirstExcess);
            Assert.AreEqual("Z", mass.FirstExcessId);
            Assert.AreEqual(210L, mass.GrossGrams);
            Assert.AreEqual(-80L, mass.RemainingGrams);
            Assert.IsFalse(mass.Fits);
            Assert.AreEqual("A", Check(Pallets, 100, 20, 130, Pieces, new[] { "a", "A", "Z" }).Mass.Value.FirstExcessId);
        }

        [Test]
        public void InsertsCanOverloadAnEmptyCase()
        {
            var mass = Check(Pallets, 100, 20, 119, Pieces, Empty).Mass.Value;
            Assert.AreEqual(Stage.Inserts, mass.FirstExcess);
            Assert.IsNull(mass.FirstExcessId);
            Assert.AreEqual(-1L, mass.RemainingGrams);
            Assert.AreEqual(Stage.Inserts, Check(Pallets, 100, 20, 119, Pieces, new[] { "Z" }).Mass.Value.FirstExcess);
            Assert.AreEqual(Stage.Tare, Check(Pallets, 100, 20, 99, Pieces, Empty).Mass.Value.FirstExcess);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Check(null, -1, -1, 0, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Mass);
            var flags = Check((Feature)128 | Pallets, 1, 0, 1, Pieces, Empty);
            Assert.AreEqual(Verdict.Unknown, flags.Status);
            Assert.IsNull(flags.Mass);
            var rejected = Check(Feature.None, -1, -1, 0, null, null);
            Assert.AreEqual(Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Mass);
        }

        [Test]
        public void InvalidIdsAndDuplicatesAreRejectedEvenAfterOverload()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, 1, 0, 1, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, 1, 0, 1, Pieces, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 1, 0, 1, new[] { Pieces[0], Pieces[0] }, Empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 1, 0, 1, new[] { new Piece(" ", 1) }, Empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 1, 0, 1, new[] { new Piece(null, 1) }, Empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 1, 0, 1, Pieces, new[] { "A", "X" }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 1, 0, 1, Pieces, new string[] { null }));
        }

        [Test]
        public void InvalidRangesAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, -1, 0, 1, Pieces, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, -1, 1, Pieces, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, 0, 0, Pieces, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, 0, 1, new[] { new Piece("A", 0) }, Empty));
        }

        [Test]
        public void OverflowIsNeverReportedAsSpareCapacity()
        {
            const long max = long.MaxValue;
            Assert.AreEqual(0L, Check(Pallets, max, 0, max, Pieces, Empty).Mass.Value.RemainingGrams);
            Assert.Throws<OverflowException>(() => Check(Pallets, max, 1, max, Pieces, Empty));
            Assert.Throws<OverflowException>(() => Check(Pallets, max, 0, max, Pieces, new[] { "A" }));
        }
    }
}
