using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlassArtSeal;

namespace Game.Tests.EditMode
{
    public sealed class B5509Tests
    {
        // WORKING_VALUE: synthetic crate and seal IDs.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Entry A = new Entry("A", "X");
        static readonly Entry B = new Entry("B", "Y");
        static readonly Entry[] Manifest = { B, A };

        [Test]
        public void MatchesIgnoreRepeatedScansAndPreserveInputs()
        {
            var scans = new[] { A, B, A };
            var first = Check(Pallets | CargoFit.Feature.Refrigeration, Manifest, scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            Assert.AreEqual(Error.None, first.Error);
            Assert.AreEqual(0, first.Result.Mismatches);
            Assert.AreEqual(0, first.Result.ExtraCrates.Count);
            Assert.AreEqual(2, first.Result.Checks.Count);
            Assert.AreEqual((B, "Y", Status.Match), first.Result.Checks[0]);
            Assert.AreEqual((A, "X", Status.Match), first.Result.Checks[1]);
            var again = Check(Pallets | CargoFit.Feature.Refrigeration, Manifest, scans);
            CollectionAssert.AreEqual(first.Result.Checks, again.Result.Checks);
            CollectionAssert.AreEqual(new[] { A, B, A }, scans);
            CollectionAssert.AreEqual(new[] { B, A }, Manifest);
        }

        [Test]
        public void SwapCountsBothCrates()
        {
            var report = Check(Pallets, Manifest, new[] { new Entry("A", "Y"), new Entry("B", "X") }).Result;
            Assert.AreEqual(2, report.Mismatches);
            Assert.AreEqual((B, "X", Status.OtherCrateSeal), report.Checks[0]);
            Assert.AreEqual((A, "Y", Status.OtherCrateSeal), report.Checks[1]);
        }

        [Test]
        public void ExtrasStaySeparateFromMissingAndForeign()
        {
            var extra = new Entry("Z", "Y");
            var lower = new Entry("a", "X");
            var scans = new[] { extra, new Entry("A", "x"), lower, extra };
            var report = Check(Pallets, Manifest, scans).Result;
            Assert.AreEqual(2, report.Mismatches);
            Assert.AreEqual(2, report.Checks.Count);
            Assert.AreEqual((B, (string)null, Status.MissingScan), report.Checks[0]);
            Assert.AreEqual((A, "x", Status.ForeignSeal), report.Checks[1]);
            CollectionAssert.AreEqual(new[] { extra, lower }, report.ExtraCrates);
        }

        [Test]
        public void EmptyScansAreValid()
        {
            var result = Check(Pallets, Manifest, System.Array.Empty<Entry>());
            Assert.AreEqual(Error.None, result.Error);
            Assert.AreEqual(2, result.Result.Mismatches);
            Assert.AreEqual(Status.MissingScan, result.Result.Checks[0].Status);
            Assert.AreEqual(Status.MissingScan, result.Result.Checks[1].Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)(-1), CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Check(declared, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Error.None, result.Error);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            Invalid(null, Manifest, Error.InvalidManifest);
            Invalid(System.Array.Empty<Entry>(), Manifest, Error.InvalidManifest);
            Invalid(new[] { A, A }, Manifest, Error.InvalidManifest);
            Invalid(new[] { A, new Entry("A", "Y") }, Manifest, Error.InvalidManifest);
            Invalid(new[] { A, new Entry("B", "X") }, Manifest, Error.InvalidManifest);
            Invalid(new[] { new Entry(" ", "Y") }, Manifest, Error.InvalidManifest);
            Invalid(new[] { new Entry("B", null) }, Manifest, Error.InvalidManifest);
        }

        [Test]
        public void RejectsMalformedScans()
        {
            Invalid(Manifest, null, Error.InvalidScan);
            Invalid(Manifest, new[] { new Entry("", "X") }, Error.InvalidScan);
            Invalid(Manifest, new[] { new Entry("Z", " ") }, Error.InvalidScan);
        }

        [Test]
        public void ConflictsInvalidateWholeReportEvenForExtras()
        {
            Invalid(Manifest, new[] { A, B, new Entry("A", "Y") }, Error.ConflictingScans);
            Invalid(Manifest, new[] { new Entry("Z", "X"), new Entry("Z", "Y") }, Error.ConflictingScans);
        }

        static void Invalid(Entry[] manifest, Entry[] scans, Error error)
        {
            var result = Check(Pallets, manifest, scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(error, result.Error);
            Assert.IsNull(result.Result);
        }
    }
}
