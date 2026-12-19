using System;
using Game.Gameplay;

using static Game.Gameplay.VeloPartsSwap;
using static Game.Gameplay.VeloPartsSwap.Branch;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: przykładowe identyfikatory i odczyty.
    public class Offline
    {
        private static readonly Entry[] Empty = Array.Empty<Entry>();

        
        public void CorrectsBothWaysAndKeepsFirstScanOrder()
        {
            var manifest = new[] { new Entry("a", A), new Entry("b", B), new Entry("c", B),
                new Entry("z", B), new Entry("d", A), new Entry("M", A), new Entry("K", B) };
            var scans = new[] { new Entry("z", A), new Entry("x", B), new Entry("b", B),
                new Entry("d", B), new Entry("a", A), new Entry("c", A), new Entry("X", A),
                new Entry("z", A), new Entry("x", B) };
            var originalManifest = (Entry[])manifest.Clone();
            var originalScans = (Entry[])scans.Clone();

            for (int run = 0; run < 2; run++)
            {
                var outcome = Check(Pallets | Refrigeration, manifest, scans);
                Verify.AreEqual(CargoFit.Verdict.Compatible, outcome.Status);
                Verify.AreEqual(new[] { "z", "c" }, outcome.Result.AToB);
                Verify.AreEqual(new[] { "d" }, outcome.Result.BToA);
                Verify.AreEqual(new[] { "K", "M" }, outcome.Result.Missing);
                Verify.AreEqual(new[] { "x", "X" }, outcome.Result.Foreign);
                Verify.AreEqual(originalManifest, manifest);
                Verify.AreEqual(originalScans, scans);
            }
        }

        
        public void NoScansLeavesAllIdsMissingInOrdinalOrder()
        {
            var plan = Check(Pallets, new[] { new Entry("a", A), new Entry("Z", B) }, Empty).Result;
            Verify.AreEqual(new[] { "Z", "a" }, plan.Missing);
            Verify.IsEmpty(plan.AToB);
            Verify.IsEmpty(plan.BToA);
            Verify.IsEmpty(plan.Foreign);
        }

        
        public void EmptyManifestOnlyReportsForeign()
        {
            var plan = Check(Pallets, Empty, new[] { new Entry("x", A) }).Result;
            Verify.AreEqual(new[] { "x" }, plan.Foreign);
            Verify.IsEmpty(plan.Missing);
            Verify.IsEmpty(plan.AToB);
            Verify.IsEmpty(plan.BToA);
        }

        
        public void RejectsConflictingLocationsEvenForForeignIds()
        {
            var scans = new[] { new Entry("x", A), new Entry("x", B) };
            Verify.Throws<ArgumentException>(() => Check(Pallets, Empty, scans));
            Verify.Throws<ArgumentException>(() => Check(Pallets, new[] { scans[0] }, scans));
        }

        
        public void RejectsDuplicateDefinitions()
        {
            var item = new Entry("x", B);
            Verify.Throws<ArgumentException>(() => Check(Pallets, new[] { item, item }, Empty));
            Verify.Throws<ArgumentException>(() => Check(Pallets, new[] { item, new Entry("x", A) }, Empty));
        }

        
        public void RejectsInvalidInputs()
        {
            Verify.Throws<ArgumentNullException>(() => Check(Pallets, null, Empty));
            Verify.Throws<ArgumentNullException>(() => Check(Pallets, Empty, null));
            foreach (string id in new[] { null, "", " ", " x", "x " })
            {
                var invalid = new[] { new Entry(id, A) };
                Verify.Throws<ArgumentException>(() => Check(Pallets, invalid, Empty));
                Verify.Throws<ArgumentException>(() => Check(Pallets, Empty, invalid));
            }
            var unknown = new[] { new Entry("x", (Branch)int.MaxValue) };
            Verify.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, unknown, Empty));
            Verify.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, Empty, unknown));
        }

        
        public void ChecksVehicleBeforeReadingInputs()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)(-1), None, LooseBulk })
            {
                var outcome = Check(declared, null, null);
                var expected = declared == None || declared == LooseBulk
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown;
                Verify.AreEqual(expected, outcome.Status);
                Verify.IsNull(outcome.Result);
            }
        }
    }
}

