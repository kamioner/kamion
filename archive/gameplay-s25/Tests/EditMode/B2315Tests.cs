using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PickupBalance;

namespace Game.Tests.EditMode
{
    public sealed class B2315Tests
    {
        // WORKING_VALUE: all IDs and quantities are synthetic.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Line[] Empty = Array.Empty<Line>();

        static void Blocked(Result result, Status expected)
        {
            Assert.AreEqual(expected, result.State);
            Assert.AreEqual(0, result.Rows.Count);
            Assert.AreEqual(null, result.TotalShortage);
            Assert.AreEqual(null, result.TotalSurplus);
        }

        [Test]
        public void ChecksDeclarationBeforeCounting()
        {
            Blocked(Calculate(null, Empty, Empty), Status.Unknown);
            Blocked(Calculate(CargoFit.Feature.None, Empty, Empty), Status.Incompatible);
            Blocked(Calculate((CargoFit.Feature)8, null, null), Status.Unknown);
            var result = Calculate(Pallets, Empty, Empty);
            Assert.AreEqual(Status.Calculated, result.State);
            Assert.AreEqual(0L, result.TotalShortage);
            Assert.AreEqual(0L, result.TotalSurplus);
        }

        [Test]
        public void KeepsShortageDespiteSurplusElsewhereAndUnorderedGoods()
        {
            var ordered = new[] { new Line("a", "X", 2), new Line("B", "X", 3), new Line("B", "X", 4) };
            var confirmed = new[] { new Line("B", "y", 1), new Line("a", "X", 5),
                new Line("B", "X", 2), new Line("B", "X", 2) };
            var result = Calculate(Pallets, ordered, confirmed);
            Assert.AreEqual(Status.Calculated, result.State);
            Assert.AreEqual(3L, result.TotalShortage);
            Assert.AreEqual(4L, result.TotalSurplus);
            Assert.AreEqual(3, result.Rows.Count);
            var first = result.Rows[0];
            Assert.AreEqual("B", first.WarehouseId);
            Assert.AreEqual("X", first.ProductId);
            Assert.AreEqual(7L, first.Ordered);
            Assert.AreEqual(4L, first.Confirmed);
            Assert.AreEqual(3L, first.Shortage);
            Assert.AreEqual(0L, first.Surplus);
            Assert.AreEqual("y", result.Rows[1].ProductId);
            Assert.AreEqual(null, result.Rows[1].Ordered);
            Assert.AreEqual(1L, result.Rows[1].Surplus);
            Assert.AreEqual("a", result.Rows[2].WarehouseId);
            Assert.AreEqual(3L, result.Rows[2].Surplus);
            Assert.AreEqual(0L, result.Rows[2].Shortage);
            Assert.AreEqual("a", ordered[0].WarehouseId);
            Assert.AreEqual("y", confirmed[0].ProductId);
        }

        [Test]
        public void SeparatesMissingFromZeroAndExactMatch()
        {
            var plan = new[] { new Line("A", "X", 2) };
            Blocked(Calculate(Pallets, null, Empty), Status.MissingData);
            Blocked(Calculate(Pallets, plan, null), Status.MissingData);
            Blocked(Calculate(Pallets, plan, new[] { new Line("A", "X", null) }), Status.MissingData);
            var absent = Calculate(Pallets, plan, Empty);
            Assert.AreEqual(null, absent.Rows[0].Confirmed);
            Assert.AreEqual(2L, absent.TotalShortage);
            var zero = Calculate(Pallets, plan, new[] { new Line("A", "X", 0) });
            Assert.AreEqual(0L, zero.Rows[0].Confirmed);
            Assert.AreEqual(2L, zero.TotalShortage);
            var exact = Calculate(Pallets, plan, plan);
            Assert.AreEqual(0L, exact.TotalShortage);
            Assert.AreEqual(0L, exact.TotalSurplus);
        }

        [Test]
        public void RejectsInvalidLinesAndOverflowWithoutPartialResults()
        {
            Blocked(Calculate(Pallets, new[] { new Line(" ", "X", 1) }, Empty), Status.InvalidInput);
            Blocked(Calculate(Pallets, Empty, new[] { new Line("A", null, 1) }), Status.InvalidInput);
            Blocked(Calculate(Pallets, Empty, new[] { new Line("A", "X", -1) }), Status.InvalidInput);
            var max = new Line("A", "X", long.MaxValue);
            var duplicate = new[] { max, new Line("A", "X", 1) };
            var distinct = new[] { max, new Line("A", "Y", 1) };
            Blocked(Calculate(Pallets, duplicate, Empty), Status.Overflow);
            Blocked(Calculate(Pallets, Empty, duplicate), Status.Overflow);
            Blocked(Calculate(Pallets, distinct, Empty), Status.Overflow);
            Blocked(Calculate(Pallets, Empty, distinct), Status.Overflow);
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, new[] { max }, Empty).TotalShortage);
        }
    }
}
