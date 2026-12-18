using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MillLots;
using static Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic IDs and numbers of whole reams.
    public class B6402Tests
    {
        [Test]
        public void SmallestMatchingLotAndIndependentSnapshot()
        {
            var stock = new[] { ("A", "S", "F", 9), ("B", "s", "F", 5),
                ("C", "S", "f", 5), ("D", "S", "F", 7), ("E", "S", "F", 4) };
            var (status, result) = Allocate(Pallets | Refrigeration, stock, "S", "F", 5);
            Assert.AreEqual(Compatible, status);
            Assert.AreEqual("D", result.LotId);
            Assert.AreEqual(7, stock[3].Item4);
            stock[3] = ("D", "S", "F", 0);
            Assert.AreEqual(5, result.Remaining.Count);
            Assert.AreEqual(9, result.Remaining["A"]);
            Assert.AreEqual(5, result.Remaining["B"]);
            Assert.AreEqual(5, result.Remaining["C"]);
            Assert.AreEqual(2, result.Remaining["D"]);
            Assert.AreEqual(4, result.Remaining["E"]);
        }

        [Test]
        public void OrdinalTieExactFitAndRepeatability()
        {
            var stock = new[] { ("a", "S", "F", 3), ("Z", "S", "F", 3) };
            for (int i = 0; i < 3; i++)
            {
                var result = Allocate(Pallets, stock, "S", "F", 3).Allocation;
                Assert.AreEqual("Z", result.LotId);
                Assert.AreEqual(0, result.Remaining["Z"]);
                Assert.AreEqual(3, result.Remaining["a"]);
                if (i == 1) Array.Reverse(stock);
            }
        }

        [Test]
        public void NeverPoolsLots()
        {
            var stock = new[] { ("A", "S", "F", 2), ("B", "S", "F", 3) };
            var (status, result) = Allocate(Pallets, stock, "S", "F", 5);
            Assert.AreEqual(Compatible, status);
            Assert.IsNull(result.LotId);
            Assert.AreEqual(2, result.Remaining["A"]);
            Assert.AreEqual(3, result.Remaining["B"]);
        }

        [Test]
        public void EmptyAndDepletedStock()
        {
            var empty = Array.Empty<(string, string, string, int)>();
            Assert.IsNull(Allocate(Pallets, empty, "S", "F", 1).Allocation.LotId);
            var zero = new[] { ("A", "S", "F", 0) };
            Assert.IsNull(Allocate(Pallets, zero, "S", "F", 1).Allocation.LotId);
        }

        [Test]
        public void MaximumCountsDoNotOverflow()
        {
            var stock = new[] { ("A", "S", "F", int.MaxValue - 1), ("B", "S", "F", int.MaxValue) };
            var result = Allocate(Pallets, stock, "S", "F", int.MaxValue).Allocation;
            Assert.AreEqual("B", result.LotId);
            Assert.AreEqual(0, result.Remaining["B"]);
        }

        [Test]
        public void CargoVerdictPrecedesAllocation()
        {
            var unknown = Allocate(null, null, null, null, 0);
            Assert.AreEqual(Unknown, unknown.Status);
            Assert.IsNull(unknown.Allocation);
            var invalid = Allocate((CargoFit.Feature)128, null, null, null, 0);
            Assert.AreEqual(Unknown, invalid.Status);
            Assert.IsNull(invalid.Allocation);
            var blocked = Allocate(None, new[] { ("A", "S", "F", 1) }, "S", "F", 1);
            Assert.AreEqual(Incompatible, blocked.Status);
            Assert.IsNull(blocked.Allocation);
        }

        [Test]
        public void InvalidRequest()
        {
            var stock = new[] { ("A", "S", "F", 1) };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, "S", "F", 1));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, stock, null, "F", 1));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, stock, "S", " ", 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, stock, "S", "F", 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, stock, "S", "F", -1));
        }

        [Test]
        public void ValidatesEveryLotEvenAfterExactFit()
        {
            void Check(string id, string shade, string format, int count)
            {
                var stock = new[] { ("A", "S", "F", 1), (id, shade, format, count) };
                Allocate(Pallets, stock, "S", "F", 1);
            }

            Assert.Throws<ArgumentException>(() => Check("A", "X", "Y", 2));
            Assert.Throws<ArgumentException>(() => Check("", "S", "F", 2));
            Assert.Throws<ArgumentException>(() => Check(" B", "S", "F", 2));
            Assert.Throws<ArgumentException>(() => Check("B", null, "F", 2));
            Assert.Throws<ArgumentException>(() => Check("B", "S", " ", 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check("B", "X", "Y", -1));
        }
    }
}
