using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StageFreightScan;

namespace Game.Tests
{
    public class B4309Tests
    {
        // WORKING_VALUE: synthetic manifest and scans.
        static readonly Entry A = new Entry("A", "Sound");
        static readonly Entry B = new Entry("B", "Sound");
        static readonly Entry Wrong = new Entry("A", "sound");
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CorrectionClosesOnce()
        {
            var scans = new[] { Wrong, Wrong, A, A, Wrong };
            var result = Evaluate(Pallets | CargoFit.Feature.LooseBulk, new[] { A }, scans);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(new[] { Decision.WrongCrew, Decision.WrongCrew, Decision.Accepted,
                Decision.Duplicate, Decision.Duplicate }, result.Decisions);
            Assert.AreEqual(0, result.Missing.Count);
            Assert.AreEqual(new[] { Wrong, Wrong, A, A, Wrong }, scans);
        }

        [Test]
        public void RepeatedForeignAndWrongScansLeaveOrdinalGaps()
        {
            var lower = new Entry("a", "Sound");
            var manifest = new[] { lower, B, A };
            var foreign = new Entry("b", "Sound");
            var result = Evaluate(Pallets, manifest, new[] { foreign, B, Wrong, foreign });
            Assert.AreEqual(Outcome.Incomplete, result.Status);
            Assert.AreEqual(new[] { Decision.ForeignCrate, Decision.Accepted,
                Decision.WrongCrew, Decision.ForeignCrate }, result.Decisions);
            Assert.AreEqual(new[] { A, lower }, result.Missing);
            Assert.AreEqual(new[] { lower, B, A }, manifest);
        }

        [Test]
        public void NoScansLeavesAllOpen()
        {
            var result = Evaluate(Pallets, new[] { B, A }, new Entry[0]);
            Assert.AreEqual(Outcome.Incomplete, result.Status);
            Assert.AreEqual(new[] { A, B }, result.Missing);
            Assert.AreEqual(0, result.Decisions.Count);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Evaluate(null, null, null).Status);
            Assert.AreEqual(Outcome.Unknown, Evaluate((CargoFit.Feature)(-1), null, null).Status);
            var blocked = Evaluate(CargoFit.Feature.None, new[] { A }, new[] { A });
            Assert.AreEqual(Outcome.Incompatible, blocked.Status);
            Assert.AreEqual(0, blocked.Decisions.Count);
            Assert.AreEqual(0, blocked.Missing.Count);
        }

        [Test]
        public void RejectsAbsentInputsAndRepeatedDefinitions()
        {
            var empty = new Entry[0];
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, null, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, empty, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { A }, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { A, A }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { A, Wrong }, empty).Status);
        }

        [TestCase(null, "Sound")]
        [TestCase("", "Sound")]
        [TestCase(" ", "Sound")]
        [TestCase("C", null)]
        [TestCase("C", "")]
        [TestCase("C", " ")]
        public void InvalidIdsDiscardPartialResults(string crate, string crew)
        {
            var bad = new Entry(crate, crew);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { bad }, new[] { A }).Status);
            var result = Evaluate(Pallets, new[] { A, B }, new[] { A, bad });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.Decisions.Count);
            Assert.AreEqual(0, result.Missing.Count);
        }
    }
}
