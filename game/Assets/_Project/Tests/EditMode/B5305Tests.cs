using System;
using Game.Gameplay;
using NUnit.Framework;
using Spool = Game.Gameplay.LoomWarp.Spool;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic spool lengths in mm and orders.
    public class B5305Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void FullYieldSubtractsEachDeadEndOnce()
        {
            var stock = new[] { new Spool("B", 35, 5), new Spool("A", 27, 3) };
            var result = LoomWarp.Calculate(Pallets | CargoFit.Feature.Refrigeration, stock, 10, 4);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Plan.Rows.Count);
            Assert.AreEqual(("B", 3L, 0L), result.Plan.Rows[0]);
            Assert.AreEqual(("A", 2L, 4L), result.Plan.Rows[1]);
            Assert.AreEqual(5L, result.Plan.TotalSegments);
            Assert.AreEqual(0L, result.Plan.Shortfall);
            Assert.AreEqual(true, result.Plan.Feasible);
        }

        [Test]
        public void ShortRemnantsCannotBeJoined()
        {
            var plan = LoomWarp.Calculate(Pallets, new[] { new Spool("a", 19, 0), new Spool("A", 2, 1) }, 10, 2).Plan;
            Assert.AreEqual(("a", 1L, 9L), plan.Rows[0]);
            Assert.AreEqual(("A", 0L, 1L), plan.Rows[1]);
            Assert.AreEqual(1L, plan.Shortfall);
            Assert.AreEqual(false, plan.Feasible);
        }

        [Test]
        public void EmptyStockAndFullyReservedSpool()
        {
            Assert.AreEqual(long.MaxValue, LoomWarp.Calculate(Pallets, Array.Empty<Spool>(), 1, long.MaxValue).Plan.Shortfall);
            var plan = LoomWarp.Calculate(Pallets, new[] { new Spool("x", 5, 5) }, 1, 1).Plan;
            Assert.AreEqual(("x", 0L, 0L), plan.Rows[0]);
            Assert.AreEqual(1L, plan.Shortfall);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = LoomWarp.Calculate(null, null, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var invalid = LoomWarp.Calculate((CargoFit.Feature)9, null, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Plan);
            var missing = LoomWarp.Calculate(CargoFit.Feature.None, null, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Plan);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var spool = new Spool("X", 1, 0);
            Assert.Throws<ArgumentNullException>(() => LoomWarp.Calculate(Pallets, null, 1, 1));
            Assert.Throws<ArgumentException>(() => LoomWarp.Calculate(Pallets, new[] { spool, spool }, 1, 1));
            foreach (string id in new[] { null, "", " ", " X" })
                Assert.Throws<ArgumentException>(() => LoomWarp.Calculate(Pallets, new[] { new Spool(id, 1, 0) }, 1, 1));
        }

        [Test]
        public void RejectsInvalidRanges()
        {
            var stock = new[] { new Spool("X", 1, 0) };
            foreach (long n in new[] { 0L, long.MinValue })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => LoomWarp.Calculate(Pallets, stock, n, 1));
                Assert.Throws<ArgumentOutOfRangeException>(() => LoomWarp.Calculate(Pallets, stock, 1, n));
            }
            foreach (var spool in new[] { new Spool("X", 0, 0), new Spool("X", 1, -1), new Spool("X", 1, 2) })
                Assert.Throws<ArgumentOutOfRangeException>(() => LoomWarp.Calculate(Pallets, new[] { spool }, 1, 1));
        }

        [Test]
        public void MaximumAndOverflow()
        {
            var max = new Spool("X", long.MaxValue, 0);
            var plan = LoomWarp.Calculate(Pallets, new[] { max }, 1, long.MaxValue).Plan;
            Assert.AreEqual(long.MaxValue, plan.TotalSegments);
            Assert.AreEqual(true, plan.Feasible);
            Assert.Throws<OverflowException>(() => LoomWarp.Calculate(Pallets, new[] { max, new Spool("Y", 1, 0) }, 1, 1));
        }

        [Test]
        public void RepeatableWithoutChangingStock()
        {
            var stock = new[] { new Spool("z", 24, 2), new Spool("a", 13, 1) };
            var copy = (Spool[])stock.Clone();
            var first = LoomWarp.Calculate(Pallets, stock, 10, 3).Plan;
            var second = LoomWarp.Calculate(Pallets, stock, 10, 3).Plan;
            for (int i = 0; i < stock.Length; i++)
            {
                Assert.AreEqual(copy[i], stock[i]);
                Assert.AreEqual(first.Rows[i], second.Rows[i]);
            }
            Assert.AreEqual(first.Shortfall, second.Shortfall);
        }
    }
}
