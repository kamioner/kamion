using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LibraryRunBranch;

namespace Game.Tests.EditMode
{
    public class B8604Tests
    {
        // WORKING_VALUE: fictional library run parameters (mass in grams).
        const CargoFit.Feature P = CargoFit.Feature.Pallets;

        [Test]
        public void GroupsByBranchOrdinalAndSplitsInManifestOrder()
        {
            var branches = new[] { "F-BIALYSTOK", "F-AUGUSTOW", "F-SUWALKI" };
            var crates = new[]
            {
                new Crate("K-1", "F-BIALYSTOK", 15000),
                new Crate("K-2", "F-AUGUSTOW", 10000),
                new Crate("K-3", "F-BIALYSTOK", 20000),
                new Crate("K-4", "F-AUGUSTOW", 10000),
                new Crate("K-5", "F-AUGUSTOW", 10000),
                new Crate("K-6", "F-BIALYSTOK", 10000)
            };

            // tare 25000 g, max gross 60000 g -> payload 35000 g, max 2 crates per pallet.
            var result = Plan(P | CargoFit.Feature.Refrigeration, branches, crates, 2, 60000, 25000);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Packed, result.Status);
            Assert.AreEqual(RefusalReason.None, result.Reason);
            Assert.IsNull(result.FailedBranchId);
            Assert.IsNull(result.FailedCrateId);
            Assert.AreEqual(4, result.Pallets.Count);

            // F-AUGUSTOW splits by crate count (2 + 1).
            Assert.AreEqual("F-AUGUSTOW", result.Pallets[0].BranchId);
            Assert.AreEqual(1, result.Pallets[0].IndexInBranch);
            Assert.AreEqual(new[] { "K-2", "K-4" }, result.Pallets[0].CrateIds);
            Assert.AreEqual(20000, result.Pallets[0].NetGrams);
            Assert.AreEqual(25000, result.Pallets[0].TareGrams);
            Assert.AreEqual(45000, result.Pallets[0].GrossGrams);

            Assert.AreEqual("F-AUGUSTOW", result.Pallets[1].BranchId);
            Assert.AreEqual(2, result.Pallets[1].IndexInBranch);
            Assert.AreEqual(new[] { "K-5" }, result.Pallets[1].CrateIds);
            Assert.AreEqual(10000, result.Pallets[1].NetGrams);
            Assert.AreEqual(25000, result.Pallets[1].TareGrams);
            Assert.AreEqual(35000, result.Pallets[1].GrossGrams);

            // F-BIALYSTOK splits by exact gross limit (K-1 + K-3 = 60000 gross, then K-6).
            Assert.AreEqual("F-BIALYSTOK", result.Pallets[2].BranchId);
            Assert.AreEqual(1, result.Pallets[2].IndexInBranch);
            Assert.AreEqual(new[] { "K-1", "K-3" }, result.Pallets[2].CrateIds);
            Assert.AreEqual(35000, result.Pallets[2].NetGrams);
            Assert.AreEqual(25000, result.Pallets[2].TareGrams);
            Assert.AreEqual(60000, result.Pallets[2].GrossGrams);

            Assert.AreEqual("F-BIALYSTOK", result.Pallets[3].BranchId);
            Assert.AreEqual(2, result.Pallets[3].IndexInBranch);
            Assert.AreEqual(new[] { "K-6" }, result.Pallets[3].CrateIds);
            Assert.AreEqual(10000, result.Pallets[3].NetGrams);
            Assert.AreEqual(25000, result.Pallets[3].TareGrams);
            Assert.AreEqual(35000, result.Pallets[3].GrossGrams);
        }

        [Test]
        public void TareAloneExceedsLimitReturnsInfeasibleWithoutPallets()
        {
            var branches = new[] { "F-A" };
            var crates = new[] { new Crate("K-1", "F-A", 15000) };

            // Exact payload fit: tare 25000 + crate 15000 == max gross 40000.
            var fits = Plan(P, branches, crates, 4, 40000, 25000);
            Assert.AreEqual(Outcome.Packed, fits.Status);
            Assert.AreEqual(1, fits.Pallets.Count);
            Assert.AreEqual(40000, fits.Pallets[0].GrossGrams);

            // Tare alone exceeds max gross limit by 1 g.
            var tareOver = Plan(P, branches, crates, 4, 24999, 25000);
            Assert.AreEqual(CargoFit.Verdict.Compatible, tareOver.Verdict);
            Assert.AreEqual(Outcome.Infeasible, tareOver.Status);
            Assert.AreEqual(RefusalReason.TareExceedsLimit, tareOver.Reason);
            Assert.IsNull(tareOver.Pallets);
            Assert.IsNull(tareOver.FailedBranchId);
            Assert.IsNull(tareOver.FailedCrateId);

            // Tare equals max gross limit: 0 g left for any crate.
            var zeroPayload = Plan(P, branches, new[] { new Crate("K-1", "F-A", 1) }, 4, 25000, 25000);
            Assert.AreEqual(Outcome.Infeasible, zeroPayload.Status);
            Assert.AreEqual(RefusalReason.CrateExceedsLimit, zeroPayload.Reason);
            Assert.IsNull(zeroPayload.Pallets);
            Assert.AreEqual("F-A", zeroPayload.FailedBranchId);
            Assert.AreEqual("K-1", zeroPayload.FailedCrateId);
        }

        [Test]
        public void SingleCrateExceedsPayloadRefusesEntireManifest()
        {
            var branches = new[] { "F-A", "F-B" };
            var crates = new[]
            {
                new Crate("K-1", "F-A", 15000),
                new Crate("K-2", "F-B", 20001),
                new Crate("K-3", "F-A", 30000)
            };

            // payload = 45000 - 25000 = 20000 g; first infeasible in manifest order is K-2.
            var refused = Plan(P, branches, crates, 4, 45000, 25000);
            Assert.AreEqual(CargoFit.Verdict.Compatible, refused.Verdict);
            Assert.AreEqual(Outcome.Infeasible, refused.Status);
            Assert.AreEqual(RefusalReason.CrateExceedsLimit, refused.Reason);
            Assert.IsNull(refused.Pallets);
            Assert.AreEqual("F-B", refused.FailedBranchId);
            Assert.AreEqual("K-2", refused.FailedCrateId);

            // Boundary: K-1 (15000) + K-2 (20000) fits; adding 1 g forces split to second pallet.
            var split = Plan(P, new[] { "F-A" },
                new[] { new Crate("K-1", "F-A", 15000), new Crate("K-2", "F-A", 20001), new Crate("K-3", "F-A", 10000) },
                4, 60000, 25000);
            Assert.AreEqual(Outcome.Packed, split.Status);
            Assert.AreEqual(2, split.Pallets.Count);
            Assert.AreEqual(new[] { "K-1" }, split.Pallets[0].CrateIds);
            Assert.AreEqual(40000, split.Pallets[0].GrossGrams);
            Assert.AreEqual(new[] { "K-2", "K-3" }, split.Pallets[1].CrateIds);
            Assert.AreEqual(55001, split.Pallets[1].GrossGrams);
        }

        [Test]
        public void EmptyManifestProducesZeroPallets()
        {
            var result = Plan(P, new[] { "F-A" }, new Crate[0], 4, 60000, 25000);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Packed, result.Status);
            Assert.AreEqual(RefusalReason.None, result.Reason);
            Assert.AreEqual(0, result.Pallets.Count);

            // No pallets are needed when there are no crates, even if tare exceeds limit.
            var noLoad = Plan(P, new string[0], new Crate[0], 1, 10000, 25000);
            Assert.AreEqual(Outcome.Packed, noLoad.Status);
            Assert.AreEqual(0, noLoad.Pallets.Count);
        }

        [Test]
        public void ChecksAllThreeCargoFitVerdictsBeforeInputs()
        {
            var cases = new[]
            {
                (Declared: (CargoFit.Feature?)null, Expected: CargoFit.Verdict.Unknown),
                (Declared: (CargoFit.Feature?)((CargoFit.Feature)99), Expected: CargoFit.Verdict.Unknown),
                (Declared: (CargoFit.Feature?)CargoFit.Feature.None, Expected: CargoFit.Verdict.Incompatible),
                (Declared: (CargoFit.Feature?)CargoFit.Feature.Refrigeration, Expected: CargoFit.Verdict.Incompatible)
            };

            foreach (var c in cases)
            {
                var result = Plan(c.Declared, null, null, 0, -1, -5);
                Assert.AreEqual(c.Expected, result.Verdict);
                Assert.AreEqual(Outcome.Blocked, result.Status);
                Assert.AreEqual(RefusalReason.None, result.Reason);
                Assert.IsNull(result.Pallets);
                Assert.IsNull(result.FailedBranchId);
                Assert.IsNull(result.FailedCrateId);
            }

            var ok = Plan(P, new string[0], new Crate[0], 1, 1000, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, ok.Verdict);
            Assert.AreEqual(Outcome.Packed, ok.Status);
        }

        [Test]
        public void RejectsInvalidDataEvenWhenTareOrCrateInfeasible()
        {
            var branches = new[] { "F-A" };
            var validCrate = new Crate("K-1", "F-A", 1000);

            Assert.AreEqual(Outcome.InvalidData, Plan(P, null, new Crate[0], 1, 1000, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(P, branches, null, 1, 1000, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(P, branches, new[] { validCrate }, 0, 1000, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(P, branches, new[] { validCrate }, 1, 0, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(P, branches, new[] { validCrate }, 1, 1000, -1).Status);

            foreach (var badBranches in new[]
            {
                new[] { "" },
                new[] { " " },
                new[] { " F-A" },
                new[] { "F-A", "F-A" }
            })
            {
                var result = Plan(P, badBranches, new Crate[0], 1, 1000, 0);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Pallets);
            }

            foreach (var badCrate in new[]
            {
                default(Crate),
                new Crate(" ", "F-A", 1000),
                new Crate(" K-2", "F-A", 1000),
                new Crate("K-1", "F-A", 1000),
                new Crate("K-2", "UNKNOWN", 1000),
                new Crate("K-2", " F-A ", 1000),
                new Crate("K-2", "F-A", 0),
                new Crate("K-2", "F-A", -10)
            })
            {
                // Even when tare alone exceeds limit, invalid data takes precedence.
                var result = Plan(P, branches, new[] { validCrate, badCrate }, 1, 100, 5000);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Pallets);
            }
        }

        [Test]
        public void LargeLongValuesDoNotOverflow()
        {
            const long max = long.MaxValue;
            var branches = new[] { "F-A" };

            var split = Plan(P, branches,
                new[] { new Crate("K-1", "F-A", 6), new Crate("K-2", "F-A", 5) },
                4, max, max - 10);
            Assert.AreEqual(Outcome.Packed, split.Status);
            Assert.AreEqual(2, split.Pallets.Count);
            Assert.AreEqual(max - 4, split.Pallets[0].GrossGrams);
            Assert.AreEqual(max - 5, split.Pallets[1].GrossGrams);

            var zeroTare = Plan(P, branches,
                new[] { new Crate("K-1", "F-A", max), new Crate("K-2", "F-A", max) },
                4, max, 0);
            Assert.AreEqual(Outcome.Packed, zeroTare.Status);
            Assert.AreEqual(2, zeroTare.Pallets.Count);
            Assert.AreEqual(max, zeroTare.Pallets[0].GrossGrams);
            Assert.AreEqual(max, zeroTare.Pallets[1].GrossGrams);

            var tareOverflow = Plan(P, branches, new[] { new Crate("K-1", "F-A", 1) }, 1, 1, max);
            Assert.AreEqual(Outcome.Infeasible, tareOverflow.Status);
            Assert.AreEqual(RefusalReason.TareExceedsLimit, tareOverflow.Reason);
            Assert.IsNull(tareOverflow.Pallets);
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInputs()
        {
            var branches = new[] { "a", "Z", "A" };
            var crates = new[]
            {
                new Crate("c1", "a", 1000),
                new Crate("c2", "Z", 2000),
                new Crate("c3", "A", 1500),
                new Crate("c4", "a", 2500)
            };
            var branchesSnapshot = branches.ToArray();
            var cratesSnapshot = crates.ToArray();

            var first = Plan(P, branches, crates, 2, 10000, 1000);
            var second = Plan(P, branches.Reverse().ToArray(),
                new[] { crates[2], crates[1], crates[0], crates[3] }, 2, 10000, 1000);

            Assert.AreEqual(new[] { "A", "Z", "a" }, first.Pallets.Select(p => p.BranchId).ToArray());
            Assert.AreEqual(first.Pallets.Select(p => p.BranchId).ToArray(),
                second.Pallets.Select(p => p.BranchId).ToArray());
            for (int i = 0; i < first.Pallets.Count; i++)
            {
                Assert.AreEqual(first.Pallets[i].IndexInBranch, second.Pallets[i].IndexInBranch);
                Assert.AreEqual(first.Pallets[i].CrateIds, second.Pallets[i].CrateIds);
                Assert.AreEqual(first.Pallets[i].GrossGrams, second.Pallets[i].GrossGrams);
            }

            // Reversing order within the same branch changes manifest-ordered pallet packing.
            var reversed = Plan(P, new[] { "F-A" },
                new[] { new Crate("K-1", "F-A", 15000), new Crate("K-2", "F-A", 20000), new Crate("K-3", "F-A", 15000) },
                3, 60000, 25000);
            var reversedFlip = Plan(P, new[] { "F-A" },
                new[] { new Crate("K-3", "F-A", 15000), new Crate("K-2", "F-A", 20000), new Crate("K-1", "F-A", 15000) },
                3, 60000, 25000);
            Assert.AreEqual(new[] { "K-1", "K-2" }, reversed.Pallets[0].CrateIds);
            Assert.AreEqual(new[] { "K-3", "K-2" }, reversedFlip.Pallets[0].CrateIds);

            Assert.AreEqual(branchesSnapshot, branches);
            Assert.AreEqual(cratesSnapshot, crates);
        }
    }
}
