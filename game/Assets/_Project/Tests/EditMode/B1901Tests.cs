using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CrateOwnerBalance;

namespace Game.Tests.EditMode
{
    public class B1901Tests
    {
        // WORKING_VALUE
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ChecksDeclarationBeforeReadingBalances()
        {
            var unknown = Calculate(null, 10, null, null);
            var blocked = Calculate(CargoFit.Feature.None, 10, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsEmpty(unknown.Rows);
            Assert.IsEmpty(blocked.Rows);
        }

        [Test]
        public void IncludesSnapshotSecondAndSeparatesOwners()
        {
            var opening = new[] { ("B", "X", 1L), ("A", "X", 4L) };
            var moves = new[] { ("A", "X", 11L, true, 5L), ("B", "X", 10L, true, 3L),
                ("A", "X", 9L, false, 1L) };
            var result = Calculate(Pallets, 10, opening, moves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("A", "X", 5L, 0L), ("B", "X", 0L, 2L) }, result.Rows);
            Assert.AreEqual(("B", "X", 1L), opening[0]);
            Assert.AreEqual(("A", "X", 11L, true, 5L), moves[0]);
        }

        [Test]
        public void SortsBothIdsOrdinallyAndCarriesCredit()
        {
            var opening = new[] { ("a", "X", -2L), ("A", "x", 1L) };
            var moves = new[] { ("A", "X", 0L, true, 1L), ("a", "X", 0L, false, 2L) };
            CollectionAssert.AreEqual(new[] { ("A", "X", 0L, 1L), ("A", "x", 1L, 0L),
                ("a", "X", 0L, 0L) }, Calculate(Pallets, 0, opening, moves).Rows);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var empty = Array.Empty<(string, string, long, bool, long)>();
            var row = ("A", "X", 1L);
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, new[] { row, row }, empty));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, new[] { (" ", "X", 1L) }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, -1, new[] { row }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Calculate(Pallets, 0, new[] { row }, new[] { ("A", "X", 0L, false, 0L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Calculate(Pallets, 0, new[] { row }, new[] { ("A", "X", -1L, true, 1L) }));
        }

        [Test]
        public void ChecksFinalMagnitudeRegardlessOfMovementOrder()
        {
            var opening = new[] { ("A", "X", long.MaxValue) };
            var issue = ("A", "X", 0L, false, 1L);
            var back = ("A", "X", 0L, true, 1L);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, opening, new[] { issue }));
            Assert.Throws<OverflowException>(() =>
                Calculate(Pallets, 0, new[] { ("A", "X", -long.MaxValue) }, new[] { back }));
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, 0, opening, new[] { issue, back }).Rows[0].Debt);
        }
    }
}
