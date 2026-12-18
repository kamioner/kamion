using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BinderySets;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic recipes and receipt totals.
    public sealed class B6409Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MultipleCopiesLimitSetsAndKeepPartialStock()
        {
            var recipe = new[] { ("a", 1), ("Z", 2) };
            var stock = new[] { ("a", 9), ("Z", 7) };
            var first = Calculate(Pallets | CargoFit.Feature.Refrigeration, 5, recipe, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(3, first.Books.CompleteBooks);
            Assert.AreEqual(2, first.Books.MissingBooks);
            Assert.AreEqual(2, first.Books.Signatures.Count);
            var z = first.Books.Signatures[0];
            var a = first.Books.Signatures[1];
            Assert.AreEqual(("Z", 1, 3L), (z.Id, z.Remaining, z.Missing));
            Assert.AreEqual(("a", 6, 0L), (a.Id, a.Remaining, a.Missing));
        }

        [Test]
        public void MissingKindLeavesAllOtherCopies()
        {
            var books = Calculate(Pallets, 4, new[] { ("A", 1), ("B", 3) }, new[] { ("A", 5) }).Books;
            Assert.AreEqual(0, books.CompleteBooks);
            Assert.AreEqual(4, books.MissingBooks);
            Assert.AreEqual(5, books.Signatures[0].Remaining);
            Assert.AreEqual(12L, books.Signatures[1].Missing);
            Assert.AreEqual(0, books.Signatures[1].Remaining);
        }

        [Test]
        public void StockCanExceedPrintRun()
        {
            var books = Calculate(Pallets, 2, new[] { ("A", 2) }, new[] { ("A", 8) }).Books;
            Assert.AreEqual(4, books.CompleteBooks);
            Assert.AreEqual(0, books.MissingBooks);
            Assert.AreEqual(0L, books.Signatures[0].Missing);
            Assert.AreEqual(0, books.Signatures[0].Remaining);
        }

        [Test]
        public void MaximumDemandUsesWideProduct()
        {
            const int max = int.MaxValue;
            var books = Calculate(Pallets, max, new[] { ("A", max) }, Array.Empty<(string, int)>()).Books;
            Assert.AreEqual(4611686014132420609L, books.Signatures[0].Missing);
            Assert.AreEqual(max, books.MissingBooks);
        }

        [Test]
        public void BlockedCoursesHaveNoResult()
        {
            var unknown = Calculate(null, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Books);
            var invalid = Calculate((CargoFit.Feature)9, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Books);
            var blocked = Calculate(CargoFit.Feature.None, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Books);
        }

        [Test]
        public void RejectsMalformedTotals()
        {
            var one = new[] { ("A", 1) };
            var twice = new[] { ("A", 1), ("A", 2) };
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, 1, null, one));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, 1, one, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, Array.Empty<(string, int)>(), one));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, twice, one));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, one, twice));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, new[] { (" ", 1) }, one));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, one, new[] { ("a", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, one, one));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 1, new[] { ("A", 0) }, one));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 1, one, new[] { ("A", -1) }));
        }

        [Test]
        public void ExactRunIsRepeatableWithoutReorderingInputs()
        {
            var recipe = new[] { ("B", 2), ("A", 1) };
            var stock = new[] { ("B", 6), ("A", 3) };
            var first = Calculate(Pallets, 3, recipe, stock).Books;
            var second = Calculate(Pallets, 3, recipe, stock).Books;
            Assert.AreEqual(3, first.CompleteBooks);
            Assert.AreEqual(0, first.MissingBooks);
            Assert.AreEqual(first.CompleteBooks, second.CompleteBooks);
            Assert.AreEqual(first.MissingBooks, second.MissingBooks);
            Assert.AreEqual(first.Signatures[0], second.Signatures[0]);
            Assert.AreEqual(first.Signatures[1], second.Signatures[1]);
            Assert.AreEqual(("B", 2), recipe[0]);
            Assert.AreEqual(("A", 1), recipe[1]);
            Assert.AreEqual(("B", 6), stock[0]);
            Assert.AreEqual(("A", 3), stock[1]);
        }
    }
}
