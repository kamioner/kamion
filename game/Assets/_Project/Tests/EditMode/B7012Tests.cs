using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DetourRental;

namespace Game.Tests
{
    // WORKING_VALUE: all times and rates in this fixture.
    public class B7012Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(0, 0)]
        [TestCase(1440, 1)]
        [TestCase(1441, 2)]
        public void StartedPeriods(long duration, long expected)
        {
            long at = 60 + duration;
            var rows = new[] { new Issue("Z", 60, at), new Issue("A", 60) };
            var result = Calculate(Pallets, rows, at, 1440, 37);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(expected, result.Result.Charges[0].Periods);
            Assert.AreEqual(expected, result.Result.Charges[1].Periods);
            Assert.AreEqual(expected * 37, result.Result.ClosedGrosze);
            Assert.AreEqual(expected * 37, result.Result.OpenEstimateGrosze);
        }

        [Test]
        public void MidnightSnapshotIsRepeatable()
        {
            var rows = new[] { new Issue("Z", 1300, 1361), new Issue("a", 1380, 1441), new Issue("A", 1440) };
            for (int i = 0; i < 2; i++)
            {
                var report = Calculate(Pallets | CargoFit.Feature.LooseBulk, rows, 1440, 60, 125).Result;
                Assert.AreEqual(250, report.ClosedGrosze);
                Assert.AreEqual(125, report.OpenEstimateGrosze);
                Assert.AreEqual(3, report.Charges.Count);
                Assert.AreEqual("Z", report.Charges[0].ItemId);
                Assert.IsTrue(report.Charges[0].Closed);
                Assert.IsFalse(report.Charges[1].Closed);
                Assert.AreEqual(125, report.Charges[1].Grosze);
                Assert.AreEqual(0, report.Charges[2].Periods);
                Assert.AreEqual("Z", rows[0].ItemId);
                Assert.AreEqual(1441, rows[1].ReturnedAt);
            }
        }

        [Test]
        public void NoReportWithoutPallets()
        {
            var rows = new[] { new Issue("Z", 0) };
            var unknown = Calculate(null, rows, 1, 1, 1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var missing = Calculate(CargoFit.Feature.None, rows, 1, 1, 1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Result);
        }

        [Test]
        public void InvalidData()
        {
            var rows = new[] { new Issue("Z", 0) };
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, 1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rows, -1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rows, 1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rows, 1, 1, -1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { rows[0], rows[0] }, 1, 1, 1));
            foreach (var bad in new[] { default(Issue), new Issue(" ", 0), new Issue(" Z", 0),
                new Issue("Z", -1), new Issue("Z", 2), new Issue("Z", 1, 0) })
                Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { bad }, 1, 1, 1));
        }

        [Test]
        public void CheckedAmounts()
        {
            var rows = new[] { new Issue("Z", 0), new Issue("A", 0) };
            Assert.AreEqual(2, Calculate(Pallets, rows, long.MaxValue, long.MaxValue, 1).Result.OpenEstimateGrosze);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, rows, 2, 1, long.MaxValue));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, rows, 1, 1, long.MaxValue));
            var closed = new[] { new Issue("Z", 0, 1), new Issue("A", 0, 1) };
            Assert.Throws<OverflowException>(() => Calculate(Pallets, closed, 1, 1, long.MaxValue));
        }
    }
}
