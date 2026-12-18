using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ApiaryBatchLock;

namespace Game.Tests
{
    public sealed class B4205Tests
    {
        // WORKING_VALUE: synthetic drum, apiary, variety and batch IDs.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Drum A = new Drum("a", "P1", "lipa");
        static readonly Drum Z = new Drum("Z", "P2", "lipa");
        static readonly Drum B = new Drum("B", "P1", "gryka");

        [Test]
        public void SameVarietyFromTwoApiariesAndRepeatedRowAreAllowed()
        {
            var drums = new[] { A, Z, B };
            var rows = new[] { new Assignment("a", "X"), new Assignment("Z", "X"),
                new Assignment("a", "X"), new Assignment("B", "Y") };
            var result = Check(Pallets | CargoFit.Feature.Refrigeration, drums, rows);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Ready, result.Status);
            CollectionAssert.AreEqual(new[] { rows[3], rows[1], rows[0] }, result.Assignments);
            Assert.IsEmpty(result.MixedBatches);
            Assert.IsEmpty(result.UnassignedDrums);
            Assert.IsEmpty(result.MultipleBatchDrums);
            CollectionAssert.AreEqual(new[] { A, Z, B }, drums);
            CollectionAssert.AreEqual(new[] { new Assignment("a", "X"), new Assignment("Z", "X"),
                new Assignment("a", "X"), new Assignment("B", "Y") }, rows);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AllConflictsAreDistinctAndOrdinal(bool reverse)
        {
            var drums = new[] { A, Z, B, new Drum("z", "P3", "lipa"), new Drum("D", "P1", "lipa") };
            var rows = new[] { new Assignment("a", "x"), new Assignment("B", "x"),
                new Assignment("a", "Y"), new Assignment("B", "Y"), new Assignment("B", "Y"),
                new Assignment("Z", "Y") };
            if (reverse) Array.Reverse(rows);
            var result = Check(Pallets, drums, rows);
            Assert.AreEqual(Outcome.Conflict, result.Status);
            CollectionAssert.AreEqual(new[] { "Y", "x" }, result.MixedBatches);
            CollectionAssert.AreEqual(new[] { "D", "z" }, result.UnassignedDrums);
            CollectionAssert.AreEqual(new[] { "B", "a" }, result.MultipleBatchDrums);
            CollectionAssert.AreEqual(new[] { new Assignment("Z", "Y") }, result.Assignments);
        }

        [Test]
        public void MixedBatchAloneBlocksRelease()
        {
            var result = Check(Pallets, new[] { A, B },
                new[] { new Assignment("a", "X"), new Assignment("B", "X") });
            Assert.AreEqual(Outcome.Conflict, result.Status);
            CollectionAssert.AreEqual(new[] { "X" }, result.MixedBatches);
        }

        [Test]
        public void EmptyManifestLeavesDrumUnassigned()
        {
            var result = Check(Pallets, new[] { A }, Array.Empty<Assignment>());
            Assert.AreEqual(Outcome.Conflict, result.Status);
            CollectionAssert.AreEqual(new[] { "a" }, result.UnassignedDrums);
        }

        [Test]
        public void TwoBatchesAloneBlockRelease()
        {
            var result = Check(Pallets, new[] { A },
                new[] { new Assignment("a", "X"), new Assignment("a", "Y") });
            Assert.AreEqual(Outcome.Conflict, result.Status);
            Assert.IsEmpty(result.Assignments);
        }

        [Test]
        public void UnknownDrumRejectsWholeManifest()
        {
            var result = Check(Pallets, new[] { A },
                new[] { new Assignment("a", "X"), new Assignment("A", "Y") });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsEmpty(result.Assignments);
        }

        [Test]
        public void MissingInputsDuplicateDefinitionsAndBlankIdsAreInvalid()
        {
            var empty = Array.Empty<Assignment>();
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, null, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { A }, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { A, A }, empty).Status);
            foreach (var id in new[] { null, "", " " })
            {
                Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { new Drum(id, "P", "v") }, empty).Status);
                Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { new Drum("a", id, "v") }, empty).Status);
                Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { new Drum("a", "P", id) }, empty).Status);
                Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { A }, new[] { new Assignment(id, "X") }).Status);
                Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { A }, new[] { new Assignment("a", id) }).Status);
            }
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Check(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Skipped, unknown.Status);
            var incompatible = Check(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.Skipped, incompatible.Status);
        }
    }
}
