using System;
using Game.Gameplay;
using NUnit.Framework;
using Book = Game.Gameplay.LibraryRunSpine.Book;

namespace Game.Tests.EditMode
{
    // Fictional scenario data (WORKING_VALUE); thickness/width in mm, mass in g.
    public sealed class B8603Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SplitsInSpineOrderByWidthAndNetMass()
        {
            var books = new[]
            {
                new Book("K-01", 40, 600),
                new Book("K-02", 50, 700),
                new Book("K-03", 30, 500),
                new Book("K-04", 20, 900),
                new Book("K-05", 10, 700),
                new Book("K-06", 25, 200)
            };

            var result = LibraryRunSpine.Pack(Pallets | CargoFit.Feature.LooseBulk, 100, 1500, books);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsTrue(result.Plan.IsFeasible);
            Assert.IsNull(result.Plan.OversizedBookId);
            Assert.AreEqual(3, result.Plan.Crates.Count);

            Assert.AreEqual(new[] { "K-01", "K-02" }, result.Plan.Crates[0].BookIds);
            Assert.AreEqual(90, result.Plan.Crates[0].UsedWidthMm);
            Assert.AreEqual(1300, result.Plan.Crates[0].UsedNetMassG);

            Assert.AreEqual(new[] { "K-03", "K-04" }, result.Plan.Crates[1].BookIds);
            Assert.AreEqual(50, result.Plan.Crates[1].UsedWidthMm);
            Assert.AreEqual(1400, result.Plan.Crates[1].UsedNetMassG);

            Assert.AreEqual(new[] { "K-05", "K-06" }, result.Plan.Crates[2].BookIds);
            Assert.AreEqual(35, result.Plan.Crates[2].UsedWidthMm);
            Assert.AreEqual(900, result.Plan.Crates[2].UsedNetMassG);
        }

        [Test]
        public void ExactInnerWidthAndExactNetMassStayInSameCrate()
        {
            var books = new[]
            {
                new Book("B-01", 40, 500),
                new Book("B-02", 60, 500),
                new Book("B-03", 100, 1000),
                new Book("B-04", 1, 1)
            };

            var result = LibraryRunSpine.Pack(Pallets, 100, 1000, books);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsTrue(result.Plan.IsFeasible);
            Assert.AreEqual(3, result.Plan.Crates.Count);

            Assert.AreEqual(new[] { "B-01", "B-02" }, result.Plan.Crates[0].BookIds);
            Assert.AreEqual(100, result.Plan.Crates[0].UsedWidthMm);
            Assert.AreEqual(1000, result.Plan.Crates[0].UsedNetMassG);

            Assert.AreEqual(new[] { "B-03" }, result.Plan.Crates[1].BookIds);
            Assert.AreEqual(100, result.Plan.Crates[1].UsedWidthMm);
            Assert.AreEqual(1000, result.Plan.Crates[1].UsedNetMassG);

            Assert.AreEqual(new[] { "B-04" }, result.Plan.Crates[2].BookIds);
            Assert.AreEqual(1, result.Plan.Crates[2].UsedWidthMm);
            Assert.AreEqual(1, result.Plan.Crates[2].UsedNetMassG);
        }

        [Test]
        public void OversizedBookReturnsFirstOffendingIdWithoutThrowing()
        {
            var wideFirst = new[]
            {
                new Book("OK-1", 40, 300),
                new Book("WIDE-1", 101, 200),
                new Book("HEAVY-2", 20, 1500)
            };
            var resWide = LibraryRunSpine.Pack(Pallets, 100, 1000, wideFirst);
            Assert.AreEqual(CargoFit.Verdict.Compatible, resWide.Status);
            Assert.IsFalse(resWide.Plan.IsFeasible);
            Assert.AreEqual("WIDE-1", resWide.Plan.OversizedBookId);
            Assert.AreEqual(0, resWide.Plan.Crates.Count);

            var heavyFirst = new[]
            {
                new Book("HEAVY-1", 20, 1001),
                new Book("WIDE-2", 120, 100)
            };
            var resHeavy = LibraryRunSpine.Pack(Pallets, 100, 1000, heavyFirst);
            Assert.AreEqual(CargoFit.Verdict.Compatible, resHeavy.Status);
            Assert.IsFalse(resHeavy.Plan.IsFeasible);
            Assert.AreEqual("HEAVY-1", resHeavy.Plan.OversizedBookId);
            Assert.AreEqual(0, resHeavy.Plan.Crates.Count);
        }

        [Test]
        public void EmptyBookListReturnsEmptyFeasiblePlan()
        {
            var result = LibraryRunSpine.Pack(Pallets, 100, 1000, Array.Empty<Book>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsTrue(result.Plan.IsFeasible);
            Assert.IsNull(result.Plan.OversizedBookId);
            Assert.AreEqual(0, result.Plan.Crates.Count);
        }

        [Test]
        public void MaxIntDimensionsDoNotOverflow()
        {
            var books = new[]
            {
                new Book("MAX-1", int.MaxValue, int.MaxValue),
                new Book("MAX-2", 1, 1)
            };
            var result = LibraryRunSpine.Pack(Pallets, int.MaxValue, int.MaxValue, books);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsTrue(result.Plan.IsFeasible);
            Assert.AreEqual(2, result.Plan.Crates.Count);
            Assert.AreEqual(int.MaxValue, result.Plan.Crates[0].UsedWidthMm);
            Assert.AreEqual(int.MaxValue, result.Plan.Crates[0].UsedNetMassG);
            Assert.AreEqual(1, result.Plan.Crates[1].UsedWidthMm);
            Assert.AreEqual(1, result.Plan.Crates[1].UsedNetMassG);
        }

        [Test]
        public void CargoFitGatePrecedesInputValidation()
        {
            var unknownNull = LibraryRunSpine.Pack(null, -1, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Status);
            Assert.IsNull(unknownNull.Plan);

            var unknownBit = LibraryRunSpine.Pack((CargoFit.Feature)8, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBit.Status);
            Assert.IsNull(unknownBit.Plan);

            var incompatibleNone = LibraryRunSpine.Pack(CargoFit.Feature.None, 0, -5, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Status);
            Assert.IsNull(incompatibleNone.Plan);

            var incompatibleOther = LibraryRunSpine.Pack(CargoFit.Feature.Refrigeration, 100, 1000, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleOther.Status);
            Assert.IsNull(incompatibleOther.Plan);
        }

        [Test]
        public void RejectsInvalidDataEvenWhenEarlierBookIsOversized()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LibraryRunSpine.Pack(Pallets, 0, 1000, Array.Empty<Book>()));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LibraryRunSpine.Pack(Pallets, 100, 0, Array.Empty<Book>()));
            Assert.Throws<ArgumentNullException>(() =>
                LibraryRunSpine.Pack(Pallets, 100, 1000, null));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunSpine.Pack(Pallets, 100, 1000, new[] { default(Book) }));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunSpine.Pack(Pallets, 100, 1000, new[] { new Book("   ", 10, 100) }));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunSpine.Pack(Pallets, 100, 1000, new[] { new Book("A", 10, 100), new Book("A", 20, 200) }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LibraryRunSpine.Pack(Pallets, 100, 1000, new[] { new Book("A", 0, 100) }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LibraryRunSpine.Pack(Pallets, 100, 1000, new[] { new Book("A", 10, -1) }));

            // Malformed second book must still throw when first book is oversized.
            Assert.Throws<ArgumentException>(() =>
                LibraryRunSpine.Pack(Pallets, 100, 1000, new[] { new Book("WIDE", 150, 100), new Book(" ", 10, 100) }));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunSpine.Pack(Pallets, 100, 1000, new[] { new Book("WIDE", 150, 100), new Book("WIDE", 10, 100) }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LibraryRunSpine.Pack(Pallets, 100, 1000, new[] { new Book("WIDE", 150, 100), new Book("BAD", 0, 100) }));
        }

        [Test]
        public void OrdinalIdsAreCaseSensitiveRepeatableAndInputUnchanged()
        {
            var books = new[]
            {
                new Book("a", 60, 400),
                new Book("A", 60, 400),
                new Book("b", 40, 400)
            };
            var original = (Book[])books.Clone();

            var first = LibraryRunSpine.Pack(Pallets, 100, 1000, books).Plan;
            var second = LibraryRunSpine.Pack(Pallets, 100, 1000, books).Plan;

            Assert.AreEqual(original, books);
            Assert.AreEqual(first.Crates.Count, second.Crates.Count);
            Assert.AreEqual(2, first.Crates.Count);
            Assert.AreEqual(new[] { "a" }, first.Crates[0].BookIds);
            Assert.AreEqual(new[] { "A", "b" }, first.Crates[1].BookIds);
            Assert.AreEqual(first.Crates[0].BookIds, second.Crates[0].BookIds);
            Assert.AreEqual(first.Crates[1].BookIds, second.Crates[1].BookIds);

            books[0] = default;
            Assert.AreEqual("a", first.Crates[0].BookIds[0]);
        }
    }
}
