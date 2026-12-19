using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LetterpressProofStock;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public sealed class B9406Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly Form[] forms = { new Form("A", 4, 2), new Form("a", 3, 1) };
        readonly Job[] jobs = {
            new Job("Z", "A", 5), new Job("Y", "A", 3),
            new Job("X", "a", 6), new Job("W", "A", 1)
        };

        [Test]
        public void ExactStockCoversSeparateRoundedRuns()
        {
            var result = Evaluate(Pallets, 11, forms, jobs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Covered, result.Status);
            Assert.AreEqual(11L, result.TotalSheets);
            Assert.IsNull(result.FirstUncoveredJobId);
        }

        [Test]
        public void ReturningToFirstFormCostsProofsAgain()
        {
            var result = Evaluate(Pallets, 9, forms, jobs);
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Assert.AreEqual("W", result.FirstUncoveredJobId);
            Assert.AreEqual(11L, result.TotalSheets);
        }

        [Test]
        public void FirstShortageAndFullDemandRepeatInInputOrder()
        {
            var before = (Job[])jobs.Clone();
            var definitions = (Form[])forms.Clone();
            var first = Evaluate(Pallets, 5, forms, jobs);
            var second = Evaluate(Pallets, 5, forms, jobs);
            Assert.AreEqual("X", first.FirstUncoveredJobId);
            Assert.AreEqual(11L, first.TotalSheets);
            Assert.AreEqual(first, second);
            CollectionAssert.AreEqual(before, jobs);
            CollectionAssert.AreEqual(definitions, forms);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Evaluate(null, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Outcome.NoPlan, unknown.Status);
            Assert.IsNull(unknown.TotalSheets);
            var blocked = Evaluate(CargoFit.Feature.None, 0, forms, jobs);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.AreEqual(Outcome.NoPlan, blocked.Status);
            Assert.IsNull(blocked.TotalSheets);
            Assert.IsNull(blocked.FirstUncoveredJobId);
        }

        [Test]
        public void InvalidDefinitionsReferencesAndRangesRejectWholePlan()
        {
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, -1, forms, jobs).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 0, null, jobs).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 0, forms, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 0, new[] { forms[0], forms[0] }, new Job[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 0, new[] { new Form("A", 0, 0) }, new Job[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 0, new[] { new Form("A", 1, -1) }, new Job[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 0, forms, new[] { jobs[0], jobs[0] }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 0, forms, new[] { new Job("J", "A", 0) }).Status);
            var bad = Evaluate(Pallets, 0, forms, new[] { jobs[0], new Job("J", "B", 1) });
            Assert.AreEqual(Outcome.InvalidData, bad.Status);
            Assert.IsNull(bad.TotalSheets);
            Assert.IsNull(bad.FirstUncoveredJobId);
        }

        [Test]
        public void MaximumRunAndCumulativeOverflow()
        {
            var huge = new Job("J", "A", long.MaxValue);
            var single = new[] { new Form("A", 1, 0) };
            Assert.AreEqual(long.MaxValue, Evaluate(Pallets, long.MaxValue, single, new[] { huge }).TotalSheets);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 0, single, new[] { huge, jobs[0] }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 0, new[] { new Form("A", 1, 1) }, new[] { huge }).Status);
            Assert.AreEqual(1L, Evaluate(Pallets, 1, new[] { new Form("A", long.MaxValue, 0) }, new[] { huge }).TotalSheets);
        }
    }
}
