using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BerryGrade;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional crate IDs and scans.
    public class B6813Tests
    {
        private const Feature Ready = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void SeparatesGradesMissingAndForeignWithoutChangingInputs()
        {
            var ids = new[] { "b", "B", "A", "Z", "C", "a" };
            var scans = new[]
            {
                new Scan("b", Grade.First), new Scan("C", Grade.Reject),
                new Scan("B", Grade.Second), new Scan("X", Grade.First),
                new Scan("A", Grade.First), new Scan("B", Grade.Second),
                new Scan("X", Grade.First)
            };
            var original = (Scan[])scans.Clone();
            var trip = Reconcile(Ready | Feature.LooseBulk, ids, scans);
            Assert.AreEqual(Verdict.Compatible, trip.Status);
            Assert.IsEmpty(trip.MissingFeatures);
            var result = trip.Result;
            Assert.AreEqual(new[] { "A", "b" }, result.First);
            Assert.AreEqual(new[] { "B" }, result.Second);
            Assert.AreEqual(new[] { "C" }, result.Rejected);
            Assert.AreEqual(new[] { "Z", "a" }, result.Missing);
            Assert.AreEqual(new[] { "X" }, result.Foreign);
            Assert.IsEmpty(result.Conflicts);
            Assert.AreEqual(3, result.AcceptedCount);
            Assert.AreEqual(4, result.GradedCount);
            Assert.AreEqual(original, scans);
            Assert.AreEqual(new[] { "b", "B", "A", "Z", "C", "a" }, ids);
            Array.Reverse(scans);
            Assert.AreEqual(result.First, Reconcile(Ready, ids, scans).Result.First);
        }

        [TestCase(Grade.First)]
        [TestCase(Grade.Second)]
        [TestCase(Grade.Reject)]
        public void ThirdScanCannotRestoreConflictedCrate(Grade third)
        {
            var ids = new[] { "A", "B", "C" };
            var scans = new[] { new Scan("B", Grade.Second), new Scan("A", Grade.First),
                new Scan("A", Grade.Reject), new Scan("A", third) };
            Assert.AreEqual(2, Reconcile(Ready, ids, new[] { scans[0], scans[1] }).Result.AcceptedCount);
            Assert.AreEqual(1, Reconcile(Ready, ids, new[] { scans[0], scans[1], scans[2] }).Result.AcceptedCount);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                var result = Reconcile(Ready, ids, scans).Result;
                Assert.AreEqual(new[] { "A" }, result.Conflicts);
                Assert.AreEqual(new[] { "C" }, result.Missing);
                Assert.AreEqual(new[] { "B" }, result.Second);
                Assert.AreEqual(1, result.AcceptedCount);
                Assert.AreEqual(ids.Length, result.GradedCount + result.Missing.Count + result.Conflicts.Count);
            }
        }

        [Test]
        public void ForeignConflictRemainsForeign()
        {
            var result = Reconcile(Ready, new[] { "a" }, new[] {
                new Scan("A", Grade.First), new Scan("A", Grade.Second) }).Result;
            Assert.AreEqual(new[] { "A" }, result.Foreign);
            Assert.AreEqual(result.Foreign, result.Conflicts);
            Assert.AreEqual(new[] { "a" }, result.Missing);
            Assert.AreEqual(0, result.GradedCount);
        }

        [Test]
        public void NoScansMeansAllMissing()
        {
            var result = Reconcile(Ready, new[] { "A" }, Array.Empty<Scan>()).Result;
            Assert.AreEqual(new[] { "A" }, result.Missing);
            Assert.AreEqual(0, result.GradedCount);
        }

        [Test]
        public void InvalidDataThrowsOnlyForCompatibleEquipment()
        {
            var ids = new[] { "A" };
            var empty = Array.Empty<Scan>();
            Assert.Throws<ArgumentNullException>(() => Reconcile(Ready, null, empty));
            Assert.Throws<ArgumentNullException>(() => Reconcile(Ready, ids, null));
            Assert.Throws<ArgumentException>(() => Reconcile(Ready, Array.Empty<string>(), empty));
            Assert.Throws<ArgumentException>(() => Reconcile(Ready, new[] { "A", "A" }, empty));
            foreach (string id in new[] { null, "", " ", " A", "A ", "A\0B" })
            {
                Assert.Throws<ArgumentException>(() => Reconcile(Ready, new[] { id }, empty));
                Assert.Throws<ArgumentException>(() => Reconcile(Ready, ids, new[] { new Scan(id, Grade.First) }));
            }
            foreach (int value in new[] { int.MinValue, 0, 4, int.MaxValue })
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    Reconcile(Ready, ids, new[] { new Scan("X", (Grade)value) }));
        }

        [Test]
        public void EquipmentCheckPrecedesCrateValidation()
        {
            CheckFit(null, Verdict.Unknown);
            CheckFit((Feature)int.MaxValue, Verdict.Unknown);
            CheckFit(Feature.None, Verdict.Incompatible, Feature.Pallets, Feature.Refrigeration);
            CheckFit(Feature.Pallets, Verdict.Incompatible, Feature.Refrigeration);
            CheckFit(Feature.Refrigeration, Verdict.Incompatible, Feature.Pallets);
        }

        private static void CheckFit(Feature? declared, Verdict expected, params Feature[] missing)
        {
            var trip = Reconcile(declared, null, null);
            Assert.AreEqual(expected, trip.Status);
            Assert.AreEqual(missing, trip.MissingFeatures);
            Assert.IsNull(trip.Result);
        }
    }
}
