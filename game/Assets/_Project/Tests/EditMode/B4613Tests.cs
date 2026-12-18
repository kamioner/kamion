using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.WindowRackNesting;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario dimensions and limits.
    public class B4613Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Series A = new Series("A", 1000, 100, 3);

        [TestCase(0, 0, 0, 0, true)]
        [TestCase(1, 1000, 1, 1000, true)]
        [TestCase(3, 1200, 1, 1200, true)]
        [TestCase(4, 2200, 2, 2200, true)]
        [TestCase(4, 2199, 2, 2200, false)]
        [TestCase(6, 2400, 2, 2400, true)]
        public void PackageBoundaries(int count, int row, int packages, int mm, bool fits)
        {
            var racks = new Rack[count];
            for (int i = 0; i < count; i++) racks[i] = new Rack(i.ToString(), "A");
            var result = Check(Pallets, new[] { A }, racks, row);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(packages, result.Plan.Packages);
            Assert.AreEqual(mm, result.Plan.LengthMm);
            Assert.AreEqual(fits, result.Plan.Fits);
            Assert.AreEqual(count == 0 ? 0 : 1, result.Plan.Groups.Count);
        }

        [Test]
        public void InterleavedSeriesUseOrdinalIdsAndLeaveInputsIntact()
        {
            var series = new[] { new Series("a", 500, 50, 1), A };
            var racks = new[] { new Rack("b", "a"), new Rack("B", "A"),
                new Rack("c", "a"), new Rack("d", "A") };
            var original = (Rack[])racks.Clone();
            var plan = Check(Pallets | CargoFit.Feature.Refrigeration, series, racks, 2100).Plan;
            Assert.AreEqual(("A", 1, 1100L), plan.Groups[0]);
            Assert.AreEqual(("a", 2, 1000L), plan.Groups[1]);
            Assert.AreEqual(3, plan.Packages);
            Assert.AreEqual(2100, plan.LengthMm);
            Assert.IsTrue(plan.Fits);
            CollectionAssert.AreEqual(original, racks);
            Assert.AreEqual("a", series[0].Id);
        }

        [Test]
        public void GatePrecedesPlanning()
        {
            var unknown = Check(null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var rejected = Check(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Plan);
        }

        [Test]
        public void RejectInvalidDefinitionsAndReturns()
        {
            var racks = new[] { new Rack("1", "A") };
            var series = new[] { A };
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, racks, 1));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, series, null, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, series, racks, -1));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { A, A }, racks, 1));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { new Series(" ", 1, 1, 1) }, racks, 1));
            Assert.Throws<ArgumentException>(() => Check(Pallets, series, new[] { racks[0], racks[0] }, 1));
            Assert.Throws<ArgumentException>(() => Check(Pallets, series, new[] { new Rack("", "A") }, 1));
            Assert.Throws<ArgumentException>(() => Check(Pallets, series, new[] { new Rack("1", null) }, 1));
            Assert.Throws<ArgumentException>(() => Check(Pallets, series, new[] { new Rack("1", "B") }, 1));
        }

        [TestCase(0, 1, 1)]
        [TestCase(10, 0, 1)]
        [TestCase(10, 11, 1)]
        [TestCase(10, 1, 0)]
        public void RejectInvalidRanges(int first, int increment, int limit)
        {
            var series = new[] { new Series("A", first, increment, limit) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, series, Array.Empty<Rack>(), 0));
        }

        [Test]
        public void CheckedLengths()
        {
            var huge = new Series("A", long.MaxValue, 1, int.MaxValue);
            var one = new Rack("1", "A");
            var two = new Rack("2", "A");
            Assert.IsTrue(Check(Pallets, new[] { huge }, new[] { one }, long.MaxValue).Plan.Fits);
            Assert.Throws<OverflowException>(() => Check(Pallets, new[] { huge }, new[] { one, two }, long.MaxValue));
            Assert.Throws<OverflowException>(() => Check(Pallets, new[] { new Series("A", long.MaxValue, 1, 1) },
                new[] { one, two }, long.MaxValue));
            Assert.Throws<OverflowException>(() => Check(Pallets, new[] { huge, new Series("B", 1, 1, 1) },
                new[] { one, new Rack("2", "B") }, long.MaxValue));
        }
    }
}
