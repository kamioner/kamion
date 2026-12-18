using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PipeHireLedger;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample contract and simulation times.
    public class B5415Tests
    {
        [Test]
        public void CapsEachCrateAndPreservesInputOrder()
        {
            var crates = new[] { new Crate("z", 100), new Crate("A", 100, 111), new Crate("a", 100, 101) };
            var first = Calculate(Pallets | Refrigeration, crates, 1440, 10, 70, 150);
            var second = Calculate(Pallets | Refrigeration, crates, 1440, 10, 70, 150);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(360L, first.Result.TotalGrosze);
            Assert.AreEqual(150L, first.Result.Charges[0].Grosze);
            Assert.AreEqual(140L, first.Result.Charges[1].Grosze);
            Assert.AreEqual(70L, first.Result.Charges[2].Grosze);
            Assert.AreEqual("z", crates[0].Id);
            Assert.AreEqual("z", first.Result.Charges[0].Id);
            Assert.AreEqual(first.Result.TotalGrosze, second.Result.TotalGrosze);
            CollectionAssert.AreEqual(first.Result.Charges, second.Result.Charges);
        }

        [TestCase(99, 0)]
        [TestCase(100, 0)]
        [TestCase(101, 1)]
        [TestCase(110, 1)]
        [TestCase(111, 2)]
        [TestCase(150, 2)]
        public void StopsAtReturnOrReport(int returned, int expected)
        {
            var report = Calculate(Pallets, new[] { new Crate("A", 100, returned) }, 120, 10, 70, 500).Result;
            Assert.AreEqual((long)expected, report.Charges[0].Periods);
            Assert.AreEqual(expected * 70L, report.TotalGrosze);
        }

        [Test]
        public void ChecksPalletsBeforeReadingContract()
        {
            var unknown = Calculate(null, null, -1, 0, -1, -1);
            var blocked = Calculate(None, null, -1, 0, -1, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var crates = new[] { new Crate("A", 0) };
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, 0, 1, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { crates[0], crates[0] }, 0, 1, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Crate(" ", 0) }, 0, 1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, crates, -1, 1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, crates, 0, 0, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, crates, 0, 1, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, crates, 0, 1, 1, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { new Crate("A", -1) }, 0, 1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { new Crate("A", 0, -1) }, 0, 1, 1, 1));
        }

        [Test]
        public void CapsBeforeMultiplicationAndChecksSum()
        {
            const long max = long.MaxValue;
            var a = new Crate("A", 0);
            var report = Calculate(Pallets, new[] { a }, max, 1, max, 99).Result;
            Assert.AreEqual(max, report.Charges[0].Periods);
            Assert.AreEqual(99L, report.TotalGrosze);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, new[] { a, new Crate("B", 0) }, 1, 1, max, max));
        }
    }
}
