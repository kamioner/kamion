using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LoomKits;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample manifests and requirements.
    public class B5301Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Line A = new Line("A", "rama", 1);
        private static Crate Box(params Line[] lines) => new Crate("S", lines);

        [Test]
        public void SplitAcrossCrates()
        {
            var check = Compare(Pallets | CargoFit.Feature.Refrigeration,
                new[] { new Line("A", "rama", 2) }, new[] { Box(A), new Crate("s", new[] { A }) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Verdict);
            Assert.AreEqual(Outcome.Complete, check.Result.Status);
            Assert.IsEmpty(check.Result.Missing);
            Assert.IsEmpty(check.Result.Surplus);
        }

        [Test]
        public void SamePartCannotMoveBetweenKits()
        {
            var b = new Line("B", "rama", 1);
            var report = Compare(Pallets, new[] { A, b }, new[] { Box(b, b) }).Result;
            Assert.AreEqual(Outcome.Infeasible, report.Status);
            Assert.AreEqual(new[] { A }, report.Missing);
            Assert.AreEqual(new[] { b }, report.Surplus);
        }

        [Test]
        public void OrdinalRepeatableWithoutSortingInputs()
        {
            var extra = new Line("a", "rama", 3);
            var z = new Line("A", "Z", 2);
            var contents = new[] { extra, A, z, A };
            var boxes = new[] { Box(contents) };
            var needs = new[] { A };
            var first = Compare(Pallets, needs, boxes).Result;
            var second = Compare(Pallets, needs, boxes).Result;
            Assert.AreEqual(Outcome.Complete, first.Status);
            Assert.AreEqual(new[] { z, A, extra }, first.Surplus);
            Assert.AreEqual(first.Surplus, second.Surplus);
            Assert.AreEqual(new[] { extra, A, z, A }, contents);
            Assert.AreEqual(new[] { A }, needs);
        }

        [Test]
        public void EmptyManifestLeavesAllRequired()
        {
            var b = new Line("B", "nicielnica", 4);
            var report = Compare(Pallets, new[] { b, A }, new Crate[0]).Result;
            Assert.AreEqual(Outcome.Infeasible, report.Status);
            Assert.AreEqual(new[] { A, b }, report.Missing);
            Assert.IsEmpty(report.Surplus);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Compare(null, null, null);
            var badFlag = Compare((CargoFit.Feature)8, null, null);
            var empty = Compare(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Unknown, badFlag.Verdict);
            Assert.IsNull(badFlag.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, empty.Verdict);
            Assert.IsNull(empty.Result);
        }

        private static void Invalid(Line[] needs, params Crate[] boxes)
        {
            Assert.AreEqual(Outcome.InvalidData, Compare(Pallets, needs, boxes).Result.Status);
        }

        [Test]
        public void InvalidDefinitions()
        {
            Invalid(null);
            Invalid(new Line[0]);
            Invalid(new[] { A, A });
            Invalid(new[] { new Line(" ", "rama", 1) });
            Invalid(new[] { new Line("A", null, 1) });
            Invalid(new[] { new Line("A", "rama", 0) });
        }

        [Test]
        public void InvalidManifest()
        {
            var needs = new[] { A };
            Invalid(needs, null);
            Invalid(needs, Box(A), Box(A));
            Invalid(needs, new Crate(" ", needs));
            Invalid(needs, new Crate("S", null));
            Invalid(needs, Box());
            Invalid(needs, Box(new Line("A", "", 1)));
            Invalid(needs, Box(new Line("A", "rama", -1)));
        }

        [Test]
        public void LimitAppliesToDeliveredQuantityBeforeSubtraction()
        {
            var max = new Line("A", "rama", int.MaxValue);
            var needs = new[] { max };
            Assert.AreEqual(Outcome.Complete, Compare(Pallets, needs, new[] { Box(max) }).Result.Status);
            Invalid(needs, Box(max), new Crate("T", new[] { A }));
        }
    }
}
