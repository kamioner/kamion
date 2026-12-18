using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PotatoRecallTrace;

namespace Game.Tests.EditMode
{
    public sealed class B3914Tests
    {
        // WORKING_VALUE: synthetic trip and identifiers.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Bin[] Manifest = { new Bin("P", "B") };
        static readonly Scan[] Empty = Array.Empty<Scan>();

        [Test]
        public void MixedTripDeduplicatesAndSortsWithoutChangingInputs()
        {
            var bins = new[] { new Bin("P", "b"), new Bin("P", "B2"), new Bin("p", "X"),
                new Bin("P", "B10"), new Bin("P", "C"), new Bin("P", "D"), new Bin("p", "Y") };
            var scans = new[] { new Scan("C", "a"), new Scan("X", "foreign"),
                new Scan("D", "Z"), new Scan("C", "a"), new Scan("b", "Z") };
            var originalBins = bins.Clone();
            var originalScans = scans.Clone();

            var result = Trace(Pallets | CargoFit.Feature.Refrigeration, "P", bins, scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual(new[] { "Z", "a" }, result.RecipientIds);
            Assert.AreEqual(new[] { "B10", "B2" }, result.UnconfirmedBinIds);
            Assert.AreEqual(originalBins, bins);
            Assert.AreEqual(originalScans, scans);
        }

        [Test]
        public void KeepsEveryDistinctRecipientOfScannedBin()
        {
            var result = Trace(Pallets, "P", Manifest, new[] { new Scan("B", "z"), new Scan("B", "Z") });
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual(new[] { "Z", "z" }, result.RecipientIds);
            Assert.AreEqual(0, result.UnconfirmedBinIds.Count);
        }

        [Test]
        public void NoScansLeavesKnownBinPending()
        {
            var result = Trace(Pallets, "P", Manifest, Empty);
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual(0, result.RecipientIds.Count);
            Assert.AreEqual(new[] { "B" }, result.UnconfirmedBinIds);
        }

        static void CheckEmpty(Result result, Outcome status)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(0, result.RecipientIds.Count);
            Assert.AreEqual(0, result.UnconfirmedBinIds.Count);
        }

        [Test]
        public void MissingLotIsDistinctFromInvalidData()
        {
            CheckEmpty(Trace(Pallets, "p", Manifest, Empty), Outcome.UnknownLot);
            CheckEmpty(Trace(Pallets, "P", Array.Empty<Bin>(), Empty), Outcome.UnknownLot);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Trace(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            CheckEmpty(unknown, Outcome.NotEvaluated);
            var incompatible = Trace(CargoFit.Feature.LooseBulk, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            CheckEmpty(incompatible, Outcome.NotEvaluated);
        }

        [Test]
        public void RejectsMissingInputsAndBlankIds()
        {
            CheckEmpty(Trace(Pallets, " ", Manifest, Empty), Outcome.InvalidData);
            CheckEmpty(Trace(Pallets, "P", null, Empty), Outcome.InvalidData);
            CheckEmpty(Trace(Pallets, "P", Manifest, null), Outcome.InvalidData);
            CheckEmpty(Trace(Pallets, "P", new[] { new Bin(null, "B") }, Empty), Outcome.InvalidData);
            CheckEmpty(Trace(Pallets, "P", new[] { new Bin("P", "") }, Empty), Outcome.InvalidData);
            CheckEmpty(Trace(Pallets, "P", Manifest, new[] { new Scan(null, "R") }), Outcome.InvalidData);
            CheckEmpty(Trace(Pallets, "P", Manifest, new[] { new Scan("B", " ") }), Outcome.InvalidData);
        }

        [Test]
        public void RejectsDuplicateAndConflictingBinDefinitions()
        {
            CheckEmpty(Trace(Pallets, "P", new[] { Manifest[0], Manifest[0] }, Empty), Outcome.InvalidData);
            CheckEmpty(Trace(Pallets, "P", new[] { Manifest[0], new Bin("Q", "B") }, Empty), Outcome.InvalidData);
        }

        [Test]
        public void OrphanScanInvalidatesWholeTrip()
        {
            var scans = new[] { new Scan("B", "R"), new Scan("missing", "X") };
            CheckEmpty(Trace(Pallets, "P", Manifest, scans), Outcome.InvalidData);
            CheckEmpty(Trace(Pallets, "Q", Manifest, scans), Outcome.InvalidData);
        }
    }
}
