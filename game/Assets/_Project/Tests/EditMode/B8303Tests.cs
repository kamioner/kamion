using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArchiveSealTrail;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate and seal IDs.
    public class B8303Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void Verify(Outcome expected, Crate[] crates, Replacement[] log,
            string id = null, int? index = null)
        {
            var result = Check(Pallets, crates, log);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(expected, result.Operation.Value.Status);
            Assert.AreEqual(id, result.Operation.Value.CrateId);
            Assert.AreEqual(index, result.Operation.Value.ReplacementIndex);
        }

        [Test]
        public void ReplaysInterleavedChangesTwiceWithoutModifyingInputs()
        {
            var crates = new[] { new Crate("B", "01", "05"), new Crate("A", "02", "04") };
            var log = new[] { new Replacement("B", "01", "03"),
                new Replacement("A", "02", "04"), new Replacement("B", "03", "05") };
            var originalCrates = (Crate[])crates.Clone();
            var originalLog = (Replacement[])log.Clone();
            Verify(Outcome.Matched, crates, log);
            Verify(Outcome.Matched, crates, log);
            CollectionAssert.AreEqual(originalCrates, crates);
            CollectionAssert.AreEqual(originalLog, log);
        }

        [Test]
        public void RejectsReturnToSpentNumber()
        {
            Verify(Outcome.ReusedSeal, new[] { new Crate("A", "1", "1") },
                new[] { new Replacement("A", "1", "2"), new Replacement("A", "2", "1") }, "A", 1);
        }

        [Test]
        public void BlocksActiveAndRetiredNumbersAcrossCrates()
        {
            var crates = new[] { new Crate("A", "1", "3"), new Crate("B", "2", "1") };
            Verify(Outcome.ReusedSeal, crates, new[] { new Replacement("B", "2", "1") }, "B", 0);
            Verify(Outcome.ReusedSeal, crates, new[] { new Replacement("A", "1", "3"),
                new Replacement("B", "2", "1") }, "B", 1);
            Verify(Outcome.ReusedSeal, crates, new[] { new Replacement("B", "2", "2") }, "B", 0);
        }

        [Test]
        public void SwapAtReceiptUsesOrdinalId()
        {
            Verify(Outcome.WrongReceipt, new[] { new Crate("a", "1", "2"),
                new Crate("Z", "2", "1") }, Array.Empty<Replacement>(), "Z");
        }

        [Test]
        public void FirstWrongOldSealPrecedesLaterEventsAndReceipt()
        {
            Verify(Outcome.WrongOldSeal, new[] { new Crate("B", "1", "3"), new Crate("A", "2", "4") },
                new[] { new Replacement("B", "1", "3"), new Replacement("B", "1", "5"),
                    new Replacement("A", "2", "3") }, "B", 1);
        }

        [Test]
        public void ReceiptUsesLastSealAndPreservesLeadingZeros()
        {
            Verify(Outcome.WrongReceipt, new[] { new Crate("A", "01", "01") },
                new[] { new Replacement("A", "01", "1") }, "A");
            Verify(Outcome.Matched, new[] { new Crate("A", "1", "1") }, Array.Empty<Replacement>());
        }

        [Test]
        public void InvalidManifestOrLogIsNotASealDiscrepancy()
        {
            var none = Array.Empty<Replacement>();
            var a = new Crate("A", "1", "1");
            Verify(Outcome.InvalidData, null, none);
            Verify(Outcome.InvalidData, new[] { a }, null);
            Verify(Outcome.InvalidData, new[] { a, new Crate("A", "2", "2") }, none);
            Verify(Outcome.InvalidData, new[] { a, new Crate("B", "1", "2") }, none);
            Verify(Outcome.InvalidData, new[] { new Crate(" ", "1", "1") }, none);
            Verify(Outcome.InvalidData, new[] { new Crate("A", null, "1") }, none);
            Verify(Outcome.InvalidData, new[] { new Crate("A", "1", "") }, none);
            Verify(Outcome.InvalidData, new[] { a }, new[] { new Replacement("A", "1", " 2") });
            Verify(Outcome.InvalidData, new[] { a }, new[] { new Replacement("A", "9", "2"),
                new Replacement("B", "1", "3") });
        }

        [Test]
        public void CargoFitRunsBeforeValidation()
        {
            var unknown = Check(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(false, unknown.Operation.HasValue);
            var unsupported = Check((CargoFit.Feature)128, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Fit);
            Assert.AreEqual(false, unsupported.Operation.HasValue);
            var incompatible = Check(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(false, incompatible.Operation.HasValue);
        }
    }
}
