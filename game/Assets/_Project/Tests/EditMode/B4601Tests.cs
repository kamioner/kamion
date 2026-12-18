using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.WindowRackManifest;

namespace Game.Tests.EditMode
{
    // All scenario data below are WORKING_VALUE.
    public sealed class B4601Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Line[] Empty = Array.Empty<Line>();

        static Line Row(string id, long qty = 1, string site = "A", int width = 900,
            int height = 1200, Opening side = Opening.Left) =>
            new Line(id, new Window(site, width, height, side), qty);

        [Test]
        public void FitGatePrecedesInputValidation()
        {
            Assert.AreEqual((CargoFit.Verdict.Unknown, (Plan)null), Compare(null, null, null));
            Assert.AreEqual((CargoFit.Verdict.Unknown, (Plan)null),
                Compare(Pallets | (CargoFit.Feature)8, null, null));
            Assert.AreEqual((CargoFit.Verdict.Incompatible, (Plan)null),
                Compare(CargoFit.Feature.None, null, null));
            var result = Compare(Pallets | CargoFit.Feature.Refrigeration, Empty, Empty);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsTrue(result.Plan.IsComplete);
        }

        [Test]
        public void RepeatedSpecsMatchAcrossDifferentLines()
        {
            var order = new[] { Row("2"), Row("1", 2) };
            var scans = new[] { Row("1", 3) };
            var plan = Compare(Pallets, order, scans).Plan;
            Assert.IsTrue(plan.IsComplete);
            CollectionAssert.AreEqual(new[] { Row("2"), Row("1", 2) }, order);
            CollectionAssert.AreEqual(new[] { Row("1", 3) }, scans);
        }

        [Test]
        public void CountsAndOrdinalSiteOrderAreIndependentOfInputOrder()
        {
            var order = new[] { Row("a", 3, "a"), Row("A", 4), Row("Z", 2, "Z") };
            var scans = new[] { Row("s", 1, "a"), Row("t", 5), Row("u", 2) };
            var plan = Compare(Pallets, order, scans).Plan;
            Assert.IsFalse(plan.IsComplete);
            CollectionAssert.AreEqual(new[] { (order[2].Spec, 2L), (order[0].Spec, 2L) }, plan.Missing);
            CollectionAssert.AreEqual(new[] { (order[1].Spec, 3L) }, plan.Surplus);
        }

        [Test]
        public void RotationSideAndSiteCannotSubstitute()
        {
            var order = new[] { Row("o", 3) };
            var scans = new[] { Row("x", site: "B"), Row("y", width: 1200, height: 900),
                Row("z", side: Opening.Right) };
            var plan = Compare(Pallets, order, scans).Plan;
            CollectionAssert.AreEqual(new[] { (order[0].Spec, 3L) }, plan.Missing);
            CollectionAssert.AreEqual(new[] { (scans[2].Spec, 1L), (scans[1].Spec, 1L),
                (scans[0].Spec, 1L) }, plan.Surplus);
        }

        [Test]
        public void OneSidedAndMaximumCounts()
        {
            var rows = new[] { Row("m", long.MaxValue, width: 1, height: int.MaxValue) };
            var extra = Compare(Pallets, Empty, rows).Plan;
            Assert.IsFalse(extra.IsComplete);
            Assert.AreEqual(long.MaxValue, extra.Surplus[0].Quantity);
            Assert.AreEqual(long.MaxValue, Compare(Pallets, rows, Empty).Plan.Missing[0].Quantity);
            Assert.IsTrue(Compare(Pallets, rows, rows).Plan.IsComplete);
            var overflow = new[] { rows[0], Row("n", width: 1, height: int.MaxValue) };
            Assert.Throws<OverflowException>(() => Compare(Pallets, overflow, rows));
            Assert.Throws<OverflowException>(() => Compare(Pallets, rows, overflow));
        }

        [Test]
        public void InvalidDataIsNotAQuantityDifference()
        {
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, Empty, null));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { Row("") }, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, Empty, new[] { Row("x", site: " ") }));
            var duplicate = new[] { Row("x"), Row("x", site: "B") };
            Assert.Throws<ArgumentException>(() => Compare(Pallets, duplicate, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, Empty, duplicate));
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, new[] { Row("x", 0) }, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, Empty, new[] { Row("x", -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, new[] { Row("x", width: 0) }, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, Empty, new[] { Row("x", height: -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Compare(Pallets, Empty, new[] { Row("x", side: (Opening)9) }));
        }
    }
}
