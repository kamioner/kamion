using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CeramicChips;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample manifests and reports.
    public class B4410Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void RepeatedPositionsCountOncePerOrdinalCarton()
        {
            var manifest = new[] { new Carton("a", 3, 3), new Carton("A", 3, 3),
                new Carton("B", 2, 3), new Carton("C", 3, 3) };
            var positions = new[] { 3, 1, 3 };
            var reports = new[] { new Report("A", positions), new Report("A", 1),
                new Report("a", 1), new Report("B", 2) };
            Assert.That(Count(Pallets, manifest, reports),
                Is.EqualTo((CargoFit.Verdict.Compatible, Outcome.Counted, 4L, 1)));
            Assert.That(positions, Is.EqualTo(new[] { 3, 1, 3 }));
            Assert.That(manifest[0].Id, Is.EqualTo("a"));
            Assert.That(reports[0].CartonId, Is.EqualTo("A"));
        }

        [Test]
        public void NoReportsExcludesPartialCartons()
        {
            var manifest = new[] { new Carton("A", 1, 2), new Carton("B", 2, 2) };
            Assert.That(Count(Pallets, manifest, new Report[0]),
                Is.EqualTo((CargoFit.Verdict.Compatible, Outcome.Counted, 0L, 1)));
        }

        [Test]
        public void NoIntactCartonIsValidEvenAtLargestPosition()
        {
            var carton = new Carton("A", int.MaxValue, int.MaxValue);
            Assert.That(Count(Pallets, new[] { carton }, new[] { new Report("A", int.MaxValue) }),
                Is.EqualTo((CargoFit.Verdict.Compatible, Outcome.Counted, 1L, 0)));
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void FitPrecedesValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            Assert.That(Count(declared, null, null), Is.EqualTo((expected, Outcome.NotEvaluated, 0L, 0)));
        }

        [TestCase("A", 0)]
        [TestCase("A", 3)]
        [TestCase("A", 4)]
        [TestCase(" ", 1)]
        [TestCase("X", 1)]
        public void BadReportRejectsWholeCount(string id, int position)
        {
            var reports = new[] { new Report("A", 1), new Report(id, position) };
            Assert.That(Count(Pallets, new[] { new Carton("A", 2, 3) }, reports),
                Is.EqualTo((CargoFit.Verdict.Compatible, Outcome.InvalidData, 0L, 0)));
        }

        [TestCase("A", 1, 1)]
        [TestCase("", 1, 1)]
        [TestCase("B", 0, 1)]
        [TestCase("B", 2, 1)]
        [TestCase("B", 1, 0)]
        public void RejectsDuplicateOrInvalidCarton(string id, int pieces, int capacity)
        {
            var manifest = new[] { new Carton("A", 1, 1), new Carton(id, pieces, capacity) };
            Assert.That(Count(Pallets, manifest, new Report[0]).Status, Is.EqualTo(Outcome.InvalidData));
        }

        [Test]
        public void RejectsMissingInputsAndEmptyReports()
        {
            var manifest = new[] { new Carton("A", 1, 1) };
            Assert.That(Count(Pallets, null, new Report[0]).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Count(Pallets, manifest, null).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Count(Pallets, manifest, new[] { new Report("A") }).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Count(Pallets, manifest, new[] { new Report("A", null) }).Status, Is.EqualTo(Outcome.InvalidData));
        }
    }
}
