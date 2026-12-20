using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Assignment = Game.Gameplay.CurlingCrateBalance.Assignment;
using CrateSpec = Game.Gameplay.CurlingCrateBalance.CrateSpec;
using Outcome = Game.Gameplay.CurlingCrateBalance.Outcome;
using SlotSpec = Game.Gameplay.CurlingCrateBalance.SlotSpec;
using Stone = Game.Gameplay.CurlingCrateBalance.Stone;
using ViolationKind = Game.Gameplay.CurlingCrateBalance.ViolationKind;

namespace Game.Tests.EditMode
{
    public class B10008Tests
    {
        // WORKING_VALUE: fictional Podlasie tournament crate dimensions (mm) and masses (g).
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void AcceptsExactFitWithinLimitsWithoutMutatingInputs()
        {
            var slots = new[]
            {
                new SlotSpec("S-B", 290, 120),
                new SlotSpec("S-A", 288, 118),
                new SlotSpec("S-C", 290, 120)
            };
            var stones = new[]
            {
                new Stone("K-1", 288, 118, 19100),
                new Stone("K-2", 290, 119, 19200),
                new Stone("K-3", 285, 115, 19000) // unassigned spare stone
            };
            var assignments = new[]
            {
                new Assignment("S-B", "K-2"),
                new Assignment("S-A", "K-1")
            };
            var crate = new CrateSpec("CR-01", 12000, 50300, slots);

            var result = CurlingCrateBalance.Check(Pallets, crate, stones, assignments);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Valid, result.Status);
            Assert.IsNotNull(result.Result);
            Assert.IsTrue(result.Result.IsValid);
            Assert.AreEqual("CR-01", result.Result.CrateId);
            Assert.AreEqual(12000, result.Result.TareMassG);
            Assert.AreEqual(38300, result.Result.StonesMassG);
            Assert.AreEqual(50300, result.Result.TotalMassG);
            Assert.AreEqual(50300, result.Result.MaxTotalMassG);
            Assert.AreEqual(2, result.Result.AssignedCount);
            Assert.AreEqual(0, result.Result.Violations.Count);
            Assert.AreEqual("S-B,S-A,S-C", string.Join(",", slots.Select(s => s.Id)));
            Assert.AreEqual("K-1,K-2,K-3", string.Join(",", stones.Select(s => s.Id)));
            Assert.AreEqual("S-B:K-2,S-A:K-1", string.Join(",", assignments.Select(a => a.SlotId + ":" + a.StoneId)));
        }

        [Test]
        public void BoundaryTareExceedsCrateLimitEvenWhenEveryStoneFits()
        {
            var slots = new[]
            {
                new SlotSpec("S-1", 290, 120),
                new SlotSpec("S-2", 290, 120)
            };
            var stones = new[]
            {
                new Stone("K-1", 288, 114, 19000),
                new Stone("K-2", 290, 120, 19100)
            };
            var assignments = new[]
            {
                new Assignment("S-1", "K-1"),
                new Assignment("S-2", "K-2")
            };
            var crate = new CrateSpec("CR-TARE", 50001, 50000, slots);

            var result = CurlingCrateBalance.Check(Pallets, crate, stones, assignments);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNotNull(result.Result);
            Assert.IsFalse(result.Result.IsValid);
            Assert.AreEqual(50001, result.Result.TareMassG);
            Assert.AreEqual(38100, result.Result.StonesMassG);
            Assert.AreEqual(88101, result.Result.TotalMassG);
            Assert.AreEqual(1, result.Result.Violations.Count);

            var violation = result.Result.Violations[0];
            Assert.AreEqual(ViolationKind.CrateMassExceeded, violation.Kind);
            Assert.AreEqual("CR-TARE", violation.CrateId);
            Assert.IsNull(violation.SlotId);
            Assert.IsNull(violation.StoneId);
            Assert.AreEqual(88101, violation.Actual);
            Assert.AreEqual(50000, violation.Limit);
            Assert.AreEqual(38101, violation.Excess);

            // Also with zero assigned stones and tare 1 g over limit.
            var emptyResult = CurlingCrateBalance.Check(Pallets, crate, stones, Array.Empty<Assignment>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, emptyResult.Fit);
            Assert.AreEqual(Outcome.Infeasible, emptyResult.Status);
            Assert.AreEqual(1, emptyResult.Result.Violations.Count);
            Assert.AreEqual(50001, emptyResult.Result.TotalMassG);
            Assert.AreEqual(1, emptyResult.Result.Violations[0].Excess);
        }

        [Test]
        public void ReportsAllViolationsWithIdsInOrdinalOrderAcrossPermutations()
        {
            var slots = new[]
            {
                new SlotSpec("s-1", 285, 115),
                new SlotSpec("S-2", 288, 118),
                new SlotSpec("S-1", 280, 110)
            };
            var stones = new[]
            {
                new Stone("K-a", 290, 118, 19500),
                new Stone("K-b", 288, 121, 19600),
                new Stone("K-c", 286, 114, 19400)
            };
            var assignments = new[]
            {
                new Assignment("s-1", "K-c"),
                new Assignment("S-2", "K-b"),
                new Assignment("S-1", "K-a")
            };
            var crate = new CrateSpec("CR-ALL", 12000, 70000, slots);

            var forward = CurlingCrateBalance.Check(Pallets, crate, stones, assignments);
            var reversed = CurlingCrateBalance.Check(
                Pallets,
                new CrateSpec("CR-ALL", 12000, 70000, slots.Reverse().ToArray()),
                stones.Reverse().ToArray(),
                assignments.Reverse().ToArray());

            Assert.AreEqual(CargoFit.Verdict.Compatible, forward.Fit);
            Assert.AreEqual(Outcome.Infeasible, forward.Status);
            Assert.AreEqual(5, forward.Result.Violations.Count);

            // Ordinal order: "S-1" < "S-2" < "s-1", then Diameter before Height, then CrateMassExceeded.
            var v = forward.Result.Violations;
            Assert.AreEqual((ViolationKind.DiameterExceeded, "S-1", "K-a", 290L, 280L),
                (v[0].Kind, v[0].SlotId, v[0].StoneId, v[0].Actual, v[0].Limit));
            Assert.AreEqual((ViolationKind.HeightExceeded, "S-1", "K-a", 118L, 110L),
                (v[1].Kind, v[1].SlotId, v[1].StoneId, v[1].Actual, v[1].Limit));
            Assert.AreEqual((ViolationKind.HeightExceeded, "S-2", "K-b", 121L, 118L),
                (v[2].Kind, v[2].SlotId, v[2].StoneId, v[2].Actual, v[2].Limit));
            Assert.AreEqual((ViolationKind.DiameterExceeded, "s-1", "K-c", 286L, 285L),
                (v[3].Kind, v[3].SlotId, v[3].StoneId, v[3].Actual, v[3].Limit));
            Assert.AreEqual((ViolationKind.CrateMassExceeded, (string)null, (string)null, 70500L, 70000L),
                (v[4].Kind, v[4].SlotId, v[4].StoneId, v[4].Actual, v[4].Limit));

            Assert.AreEqual(forward.Status, reversed.Status);
            Assert.AreEqual(forward.Result.TotalMassG, reversed.Result.TotalMassG);
            CollectionAssert.AreEqual(forward.Result.Violations, reversed.Result.Violations);
        }

        [Test]
        public void ChecksCargoFitVerdictsBeforeInputValidation()
        {
            var badCrate = default(CrateSpec);

            var unknownNull = CurlingCrateBalance.Check(null, badCrate, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.CargoBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Result);

            var unknownFlag = CurlingCrateBalance.Check((CargoFit.Feature)999, badCrate, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.CargoBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Result);

            var incompatible = CurlingCrateBalance.Check(CargoFit.Feature.Refrigeration, badCrate, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.CargoBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Result);

            var compatible = CurlingCrateBalance.Check(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                new CrateSpec("CR-OK", 0, 1000, Array.Empty<SlotSpec>()),
                Array.Empty<Stone>(),
                Array.Empty<Assignment>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Valid, compatible.Status);
            Assert.IsNotNull(compatible.Result);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesDuplicatesAndMassOverflow()
        {
            var okSlots = new[] { new SlotSpec("S1", 290, 120), new SlotSpec("S2", 290, 120) };
            var okStones = new[] { new Stone("K1", 280, 110, 19000), new Stone("K2", 280, 110, 19000) };
            var okCrate = new CrateSpec("CR1", 10000, 60000, okSlots);
            var okAssign = new[] { new Assignment("S1", "K1") };

            // Null lists / blank crate id / bad crate mass limits.
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, default, okStones, okAssign).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, okCrate, null, okAssign).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, okCrate, okStones, null).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, new CrateSpec(" ", 10, 100, okSlots), okStones, okAssign).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, new CrateSpec("CR1", -1, 100, okSlots), okStones, okAssign).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, new CrateSpec("CR1", 0, 0, okSlots), okStones, okAssign).Status);

            // Bad slot / duplicate slot id.
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, new CrateSpec("CR1", 0, 100, new[] { new SlotSpec("", 10, 10) }), okStones, Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, new CrateSpec("CR1", 0, 100, new[] { new SlotSpec("S1", 0, 10) }), okStones, Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, new CrateSpec("CR1", 0, 100, new[] { new SlotSpec("S1", 10, -5) }), okStones, Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, new CrateSpec("CR1", 0, 100, new[] { new SlotSpec("S1", 10, 10), new SlotSpec("S1", 12, 12) }), okStones, Array.Empty<Assignment>()).Status);

            // Bad stone / duplicate stone id.
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, okCrate, new[] { new Stone(" ", 10, 10, 10) }, Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, okCrate, new[] { new Stone("K1", 0, 10, 10) }, Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, okCrate, new[] { new Stone("K1", 10, 0, 10) }, Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, okCrate, new[] { new Stone("K1", 10, 10, 0) }, Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, okCrate, new[] { new Stone("K1", 10, 10, 10), new Stone("K1", 10, 10, 11) }, Array.Empty<Assignment>()).Status);

            // Unknown references and duplicate slot/stone assignments.
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, okCrate, okStones, new[] { new Assignment("MISS", "K1") }).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, okCrate, okStones, new[] { new Assignment("S1", "MISS") }).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, okCrate, okStones, new[] { new Assignment("S1", "K1"), new Assignment("S1", "K2") }).Status);
            Assert.AreEqual(Outcome.InvalidData, CurlingCrateBalance.Check(Pallets, okCrate, okStones, new[] { new Assignment("S1", "K1"), new Assignment("S2", "K1") }).Status);

            // Int64 mass overflow in stone sum and in tare + stone sum.
            var hugeStones = new[]
            {
                new Stone("K1", 280, 110, long.MaxValue),
                new Stone("K2", 280, 110, 1)
            };
            Assert.AreEqual(
                Outcome.InvalidData,
                CurlingCrateBalance.Check(
                    Pallets,
                    new CrateSpec("CR-OVF1", 0, long.MaxValue, okSlots),
                    hugeStones,
                    new[] { new Assignment("S1", "K1"), new Assignment("S2", "K2") }).Status);

            Assert.AreEqual(
                Outcome.InvalidData,
                CurlingCrateBalance.Check(
                    Pallets,
                    new CrateSpec("CR-OVF2", 1, long.MaxValue, okSlots),
                    new[] { new Stone("K1", 280, 110, long.MaxValue) },
                    new[] { new Assignment("S1", "K1") }).Status);

            // Exact Int64 boundary without overflow succeeds.
            var maxExact = CurlingCrateBalance.Check(
                Pallets,
                new CrateSpec("CR-MAX", 1, long.MaxValue, okSlots),
                new[] { new Stone("K1", 280, 110, long.MaxValue - 1) },
                new[] { new Assignment("S1", "K1") });
            Assert.AreEqual(Outcome.Valid, maxExact.Status);
            Assert.AreEqual(long.MaxValue, maxExact.Result.TotalMassG);
        }

        [Test]
        public void IsDeterministicAcrossRepeatedCalls()
        {
            var slots = new[] { new SlotSpec("S-A", 280, 110), new SlotSpec("S-B", 290, 120) };
            var stones = new[] { new Stone("K-1", 285, 115, 19500), new Stone("K-2", 290, 120, 19500) };
            var assignments = new[] { new Assignment("S-B", "K-2"), new Assignment("S-A", "K-1") };
            var crate = new CrateSpec("CR-REP", 12000, 50000, slots);

            var first = CurlingCrateBalance.Check(Pallets, crate, stones, assignments);
            for (int i = 0; i < 5; i++)
            {
                var next = CurlingCrateBalance.Check(Pallets, crate, stones, assignments);
                Assert.AreEqual(first.Fit, next.Fit);
                Assert.AreEqual(first.Status, next.Status);
                Assert.AreEqual(first.Result.TotalMassG, next.Result.TotalMassG);
                CollectionAssert.AreEqual(first.Result.Violations, next.Result.Violations);
            }
        }
    }
}
