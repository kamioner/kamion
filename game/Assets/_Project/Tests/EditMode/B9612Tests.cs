using System;
using Game.Gameplay;
using NUnit.Framework;
using Carton = Game.Gameplay.ShuttleTubeSeal.Carton;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic carton and seal IDs for a fictional badminton delivery.
    public sealed class B9612Tests
    {
        static readonly Carton A = new Carton("TUBE-A", "SEAL-11");
        static readonly Carton WrongA = new Carton("TUBE-A", "SEAL-99");
        static readonly Carton B = new Carton("TUBE-B", "SEAL-22");
        static readonly Carton C = new Carton("TUBE-C", "SEAL-33");
        static readonly Carton D = new Carton("TUBE-D", "SEAL-44");
        static readonly Carton Foreign = new Carton("TUBE-X", "SEAL-77");

        [Test]
        public void TypicalReceiptSeparatesFourOutcomes()
        {
            var manifest = new[] { B, A, C, D };
            var scans = new[] { C, WrongA, Foreign, B, WrongA };
            var originalManifest = (Carton[])manifest.Clone();
            var originalScans = (Carton[])scans.Clone();
            var result = ShuttleTubeSeal.Check(Feature.Pallets | Feature.Refrigeration, manifest, scans);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.IsFalse(result.Result.CanAccept);
            CollectionAssert.AreEqual(new[] { "TUBE-D" }, result.Result.Missing);
            CollectionAssert.AreEqual(new[] { "TUBE-X" }, result.Result.Foreign);
            CollectionAssert.AreEqual(new[] { "TUBE-A" }, result.Result.Mismatched);
            CollectionAssert.AreEqual(new[] { "TUBE-C", "TUBE-B" }, result.Result.Accepted);
            CollectionAssert.IsEmpty(result.Result.Review);
            CollectionAssert.AreEqual(originalManifest, manifest);
            CollectionAssert.AreEqual(originalScans, scans);
        }

        [Test]
        public void IdenticalRepeatIsSkipped()
        {
            var result = ShuttleTubeSeal.Check(Feature.Pallets, new[] { A }, new[] { A, A, A });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.IsTrue(result.Result.CanAccept);
            CollectionAssert.AreEqual(new[] { "TUBE-A" }, result.Result.Accepted);
            CollectionAssert.IsEmpty(result.Result.Review);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RepeatScanWithDifferentSealInvalidatesReceipt(bool correctFirst)
        {
            var scans = correctFirst
                ? new[] { A, WrongA, A }
                : new[] { WrongA, A, WrongA };
            var result = ShuttleTubeSeal.Check(Feature.Pallets, new[] { A }, scans);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.IsFalse(result.Result.CanAccept);
            CollectionAssert.AreEqual(new[] { "TUBE-A" }, result.Result.Review);
            CollectionAssert.IsEmpty(result.Result.Accepted);
            CollectionAssert.IsEmpty(result.Result.Mismatched);
            CollectionAssert.IsEmpty(result.Result.Missing);
            CollectionAssert.IsEmpty(result.Result.Foreign);
        }

        [Test]
        public void ForeignConflictStaysVisibleAndMissingUsesOrdinal()
        {
            var lower = new Carton("tube-a", "SEAL-55");
            var manifest = new[] { lower, A, D };
            var scans = new[] { A, Foreign, new Carton("TUBE-X", "SEAL-88") };
            var report = ShuttleTubeSeal.Check(Feature.Pallets, manifest, scans).Result;
            CollectionAssert.AreEqual(new[] { "TUBE-D", "tube-a" }, report.Missing);
            CollectionAssert.AreEqual(new[] { "TUBE-X" }, report.Foreign);
            CollectionAssert.AreEqual(new[] { "TUBE-X" }, report.Review);
            CollectionAssert.AreEqual(new[] { "TUBE-A" }, report.Accepted);
            Assert.IsFalse(report.CanAccept);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.Refrigeration, Verdict.Incompatible)]
        public void GateReturnsVerdictWithoutResult(Feature? declared, Verdict expected)
        {
            var result = ShuttleTubeSeal.Check(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void CompatibleDeclarationProducesResult()
        {
            var result = ShuttleTubeSeal.Check(Feature.Pallets, new[] { A }, new[] { A });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.IsNotNull(result.Result);
            Assert.IsTrue(result.Result.CanAccept);
        }

        [Test]
        public void RejectsInvalidData()
        {
            const Feature p = Feature.Pallets;
            var valid = new[] { A };
            Assert.Throws<ArgumentNullException>(() => ShuttleTubeSeal.Check(p, null, valid));
            Assert.Throws<ArgumentNullException>(() => ShuttleTubeSeal.Check(p, valid, null));
            Assert.Throws<ArgumentException>(() => ShuttleTubeSeal.Check(p, new[] { A, A }, valid));
            Assert.Throws<ArgumentException>(() => ShuttleTubeSeal.Check(p, new[] { A, WrongA }, valid));
            Assert.Throws<ArgumentException>(() =>
                ShuttleTubeSeal.Check(p, new[] { A, new Carton("TUBE-B", "SEAL-11") }, valid));
            foreach (var bad in new[] { default(Carton), new Carton("", "SEAL-11"), new Carton("TUBE-A", " ") })
            {
                Assert.Throws<ArgumentException>(() => ShuttleTubeSeal.Check(p, new[] { bad }, valid));
                Assert.Throws<ArgumentException>(() => ShuttleTubeSeal.Check(p, valid, new[] { bad }));
            }
        }

        [Test]
        public void RepeatDoesNotMutateInputs()
        {
            var manifest = new[] { D, A, B };
            var scans = new[] { B, A, A, Foreign };
            var originalManifest = (Carton[])manifest.Clone();
            var originalScans = (Carton[])scans.Clone();
            var first = ShuttleTubeSeal.Check(Feature.Pallets, manifest, scans);
            var second = ShuttleTubeSeal.Check(Feature.Pallets, manifest, scans);
            CollectionAssert.AreEqual(new[] { "TUBE-D" }, first.Result.Missing);
            CollectionAssert.AreEqual(first.Result.Missing, second.Result.Missing);
            CollectionAssert.AreEqual(first.Result.Foreign, second.Result.Foreign);
            CollectionAssert.AreEqual(first.Result.Mismatched, second.Result.Mismatched);
            CollectionAssert.AreEqual(first.Result.Accepted, second.Result.Accepted);
            CollectionAssert.AreEqual(first.Result.Review, second.Result.Review);
            CollectionAssert.AreEqual(originalManifest, manifest);
            CollectionAssert.AreEqual(originalScans, scans);
        }
    }
}
