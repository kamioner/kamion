using System;
using Game.Gameplay;
using NUnit.Framework;
using PebbleWater = Game.Gameplay.CurlingPebbleWater;
using Hall = Game.Gameplay.CurlingPebbleWater.Hall;
using WaterClass = Game.Gameplay.CurlingPebbleWater.WaterClass;
using Session = Game.Gameplay.CurlingPebbleWater.Session;

namespace Game.Tests.EditMode
{
    // B-10006: fictional Podlasie curling tournament scenario data, all volumes in ml (WORKING_VALUE).
    public sealed class B10006Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        // Fictional distilled-water canister capacities in ml (WORKING_VALUE).
        private const long StandardCanisterMl = 5000L;
        private const long ProCanisterMl = 10000L;

        [Test]
        public void TypicalScenarioAggregatesByHallAndClassWithCanistersAndSurplus()
        {
            var halls = new[]
            {
                new Hall("HALA-SUWALKI"),
                new Hall("HALA-BIALYSTOK"),
                new Hall("HALA-LOMZA")
            };
            var classes = new[]
            {
                new WaterClass("PEBBLE-PRO", ProCanisterMl),
                new WaterClass("PEBBLE-STD", StandardCanisterMl)
            };
            var sessions = new[]
            {
                // HALA-BIALYSTOK / PEBBLE-STD: 2200 + 3400 = 5600 ml -> 2 x 5000 = 10000 ml (surplus 4400)
                new Session("SES-02", "HALA-BIALYSTOK", "PEBBLE-STD", 2200L),
                // HALA-SUWALKI / PEBBLE-STD: 5000 ml exact -> 1 x 5000 = 5000 ml (surplus 0)
                new Session("SES-04", "HALA-SUWALKI", "PEBBLE-STD", 5000L),
                // HALA-BIALYSTOK / PEBBLE-PRO: 12500 ml -> 2 x 10000 = 20000 ml (surplus 7500)
                new Session("SES-03", "HALA-BIALYSTOK", "PEBBLE-PRO", 12500L),
                // Same hall & class as SES-02 (event order preserved: SES-02, SES-01)
                new Session("SES-01", "HALA-BIALYSTOK", "PEBBLE-STD", 3400L),
                // HALA-LOMZA has no sessions -> 0 demand, 0 canisters, 0 surplus
            };

            var result = PebbleWater.Evaluate(Pallets, halls, classes, sessions);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(PebbleWater.Status.Complete, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(23100L, result.TotalDemandMl);
            Assert.AreEqual(5L, result.TotalCanisters);
            Assert.AreEqual(35000L, result.TotalSuppliedMl);
            Assert.AreEqual(11900L, result.TotalSurplusMl);
            Assert.AreEqual(3, result.ByHall.Count);
            Assert.AreEqual(2, result.ByClass.Count);
            Assert.AreEqual(3, result.Allocations.Count);

            // Halls ordered ordinal: HALA-BIALYSTOK, HALA-LOMZA, HALA-SUWALKI
            var bialystok = result.ByHall[0];
            Assert.AreEqual("HALA-BIALYSTOK", bialystok.HallId);
            Assert.AreEqual(18100L, bialystok.TotalDemandMl);
            Assert.AreEqual(4L, bialystok.TotalCanisters);
            Assert.AreEqual(30000L, bialystok.TotalSuppliedMl);
            Assert.AreEqual(11900L, bialystok.TotalSurplusMl);
            Assert.AreEqual(2, bialystok.ByClass.Count);

            var biaPro = bialystok.ByClass[0];
            Assert.AreEqual("PEBBLE-PRO", biaPro.ClassId);
            Assert.AreEqual(12500L, biaPro.DemandMl);
            Assert.AreEqual(2L, biaPro.CanisterCount);
            Assert.AreEqual(20000L, biaPro.SuppliedMl);
            Assert.AreEqual(7500L, biaPro.SurplusMl);
            CollectionAssert.AreEqual(new[] { "SES-03" }, biaPro.SessionIds);

            var biaStd = bialystok.ByClass[1];
            Assert.AreEqual("PEBBLE-STD", biaStd.ClassId);
            Assert.AreEqual(5600L, biaStd.DemandMl);
            Assert.AreEqual(2L, biaStd.CanisterCount);
            Assert.AreEqual(10000L, biaStd.SuppliedMl);
            Assert.AreEqual(4400L, biaStd.SurplusMl);
            CollectionAssert.AreEqual(new[] { "SES-02", "SES-01" }, biaStd.SessionIds);

            var lomza = result.ByHall[1];
            Assert.AreEqual("HALA-LOMZA", lomza.HallId);
            Assert.AreEqual(0L, lomza.TotalDemandMl);
            Assert.AreEqual(0L, lomza.TotalCanisters);
            Assert.AreEqual(0L, lomza.TotalSuppliedMl);
            Assert.AreEqual(0L, lomza.TotalSurplusMl);
            Assert.AreEqual(0, lomza.ByClass.Count);

            var suwalki = result.ByHall[2];
            Assert.AreEqual("HALA-SUWALKI", suwalki.HallId);
            Assert.AreEqual(5000L, suwalki.TotalDemandMl);
            Assert.AreEqual(1L, suwalki.TotalCanisters);
            Assert.AreEqual(5000L, suwalki.TotalSuppliedMl);
            Assert.AreEqual(0L, suwalki.TotalSurplusMl);
            Assert.AreEqual(1, suwalki.ByClass.Count);
            Assert.AreEqual("PEBBLE-STD", suwalki.ByClass[0].ClassId);
            CollectionAssert.AreEqual(new[] { "SES-04" }, suwalki.ByClass[0].SessionIds);

            // Classes ordered ordinal: PEBBLE-PRO, PEBBLE-STD
            var classPro = result.ByClass[0];
            Assert.AreEqual("PEBBLE-PRO", classPro.ClassId);
            Assert.AreEqual(ProCanisterMl, classPro.CanisterVolumeMl);
            Assert.AreEqual(12500L, classPro.TotalDemandMl);
            Assert.AreEqual(2L, classPro.TotalCanisters);
            Assert.AreEqual(20000L, classPro.TotalSuppliedMl);
            Assert.AreEqual(7500L, classPro.TotalSurplusMl);

            var classStd = result.ByClass[1];
            Assert.AreEqual("PEBBLE-STD", classStd.ClassId);
            Assert.AreEqual(StandardCanisterMl, classStd.CanisterVolumeMl);
            Assert.AreEqual(10600L, classStd.TotalDemandMl);
            Assert.AreEqual(3L, classStd.TotalCanisters);
            Assert.AreEqual(15000L, classStd.TotalSuppliedMl);
            Assert.AreEqual(4400L, classStd.TotalSurplusMl);
        }

        [Test]
        public void BoundarySameHallSharesCanisterDifferentHallsCannot()
        {
            var halls = new[]
            {
                new Hall("HALA-A"),
                new Hall("HALA-B")
            };
            var classes = new[]
            {
                new WaterClass("PEBBLE-STD", StandardCanisterMl)
            };
            // Combined demand across halls is 2000 + 2500 + 500 = 5000 ml (exact single canister),
            // but HALA-A (4500 ml) and HALA-B (500 ml) cannot share a canister.
            var sessions = new[]
            {
                new Session("S1", "HALA-A", "PEBBLE-STD", 2000L),
                new Session("S2", "HALA-A", "PEBBLE-STD", 2500L),
                new Session("S3", "HALA-B", "PEBBLE-STD", 500L)
            };

            var result = PebbleWater.Evaluate(Pallets, halls, classes, sessions);

            Assert.AreEqual(PebbleWater.Status.Complete, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(5000L, result.TotalDemandMl);
            Assert.AreEqual(2L, result.TotalCanisters);
            Assert.AreEqual(10000L, result.TotalSuppliedMl);
            Assert.AreEqual(5000L, result.TotalSurplusMl);

            var hallA = result.ByHall[0];
            Assert.AreEqual("HALA-A", hallA.HallId);
            Assert.AreEqual(4500L, hallA.TotalDemandMl);
            Assert.AreEqual(1L, hallA.TotalCanisters);
            Assert.AreEqual(5000L, hallA.TotalSuppliedMl);
            Assert.AreEqual(500L, hallA.TotalSurplusMl);
            CollectionAssert.AreEqual(new[] { "S1", "S2" }, hallA.ByClass[0].SessionIds);

            var hallB = result.ByHall[1];
            Assert.AreEqual("HALA-B", hallB.HallId);
            Assert.AreEqual(500L, hallB.TotalDemandMl);
            Assert.AreEqual(1L, hallB.TotalCanisters);
            Assert.AreEqual(5000L, hallB.TotalSuppliedMl);
            Assert.AreEqual(4500L, hallB.TotalSurplusMl);
            CollectionAssert.AreEqual(new[] { "S3" }, hallB.ByClass[0].SessionIds);

            // Different classes in the same hall cannot share canisters either.
            var twoClasses = new[]
            {
                new WaterClass("PEBBLE-STD", StandardCanisterMl),
                new WaterClass("PEBBLE-FINE", StandardCanisterMl)
            };
            var sameHallDiffClass = new[]
            {
                new Session("S-STD", "HALA-A", "PEBBLE-STD", 2500L),
                new Session("S-FINE", "HALA-A", "PEBBLE-FINE", 2500L)
            };
            var splitResult = PebbleWater.Evaluate(Pallets, new[] { new Hall("HALA-A") }, twoClasses, sameHallDiffClass);
            Assert.AreEqual(PebbleWater.Status.Complete, splitResult.State);
            Assert.AreEqual(5000L, splitResult.TotalDemandMl);
            Assert.AreEqual(2L, splitResult.TotalCanisters);
            Assert.AreEqual(10000L, splitResult.TotalSuppliedMl);
            Assert.AreEqual(5000L, splitResult.TotalSurplusMl);
        }

        [Test]
        public void ZeroDemandExactPlusOneAndEmptyInputsWorkCorrectly()
        {
            var halls = new[] { new Hall("HALA-Z") };
            var classes = new[] { new WaterClass("PEBBLE-STD", StandardCanisterMl) };

            var zeroSession = PebbleWater.Evaluate(
                Pallets,
                halls,
                classes,
                new[] { new Session("S-ZERO", "HALA-Z", "PEBBLE-STD", 0L) });
            Assert.AreEqual(PebbleWater.Status.Complete, zeroSession.State);
            Assert.AreEqual(0L, zeroSession.TotalDemandMl);
            Assert.AreEqual(0L, zeroSession.TotalCanisters);
            Assert.AreEqual(0L, zeroSession.TotalSuppliedMl);
            Assert.AreEqual(0L, zeroSession.TotalSurplusMl);
            Assert.AreEqual(1, zeroSession.Allocations.Count);
            CollectionAssert.AreEqual(new[] { "S-ZERO" }, zeroSession.Allocations[0].SessionIds);

            var plusOne = PebbleWater.Evaluate(
                Pallets,
                halls,
                classes,
                new[]
                {
                    new Session("S-EXACT", "HALA-Z", "PEBBLE-STD", StandardCanisterMl),
                    new Session("S-DROP", "HALA-Z", "PEBBLE-STD", 1L)
                });
            Assert.AreEqual(PebbleWater.Status.Complete, plusOne.State);
            Assert.AreEqual(5001L, plusOne.TotalDemandMl);
            Assert.AreEqual(2L, plusOne.TotalCanisters);
            Assert.AreEqual(10000L, plusOne.TotalSuppliedMl);
            Assert.AreEqual(4999L, plusOne.TotalSurplusMl);

            var emptyAll = PebbleWater.Evaluate(
                Pallets,
                Array.Empty<Hall>(),
                Array.Empty<WaterClass>(),
                Array.Empty<Session>());
            Assert.AreEqual(PebbleWater.Status.Complete, emptyAll.State);
            Assert.AreEqual(0L, emptyAll.TotalDemandMl);
            Assert.AreEqual(0L, emptyAll.TotalCanisters);
            Assert.AreEqual(0, emptyAll.ByHall.Count);
            Assert.AreEqual(0, emptyAll.ByClass.Count);
            Assert.AreEqual(0, emptyAll.Allocations.Count);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = PebbleWater.Evaluate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.AreEqual(PebbleWater.Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasPlan);
            Assert.AreEqual(0, unknownNull.ByHall.Count);
            Assert.AreEqual(0, unknownNull.Allocations.Count);

            var unknownBits = PebbleWater.Evaluate((CargoFit.Feature)16, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(0, unknownBits.MissingFeatures.Count);
            Assert.AreEqual(PebbleWater.Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasPlan);

            var incompatibleNone = PebbleWater.Evaluate(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleNone.MissingFeatures);
            Assert.AreEqual(PebbleWater.Status.Incompatible, incompatibleNone.State);
            Assert.IsFalse(incompatibleNone.HasPlan);
            Assert.AreEqual(0, incompatibleNone.Allocations.Count);

            var incompatibleRefrig = PebbleWater.Evaluate(CargoFit.Feature.Refrigeration, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRefrig.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleRefrig.MissingFeatures);
            Assert.AreEqual(PebbleWater.Status.Incompatible, incompatibleRefrig.State);
            Assert.IsFalse(incompatibleRefrig.HasPlan);

            var compatibleExtra = PebbleWater.Evaluate(
                Pallets | CargoFit.Feature.LooseBulk,
                new[] { new Hall("HALA-A") },
                new[] { new WaterClass("PEBBLE-STD", StandardCanisterMl) },
                new[] { new Session("S1", "HALA-A", "PEBBLE-STD", 1000L) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(0, compatibleExtra.MissingFeatures.Count);
            Assert.AreEqual(PebbleWater.Status.Complete, compatibleExtra.State);
            Assert.IsTrue(compatibleExtra.HasPlan);
            Assert.AreEqual(1L, compatibleExtra.TotalCanisters);
            Assert.AreEqual(4000L, compatibleExtra.TotalSurplusMl);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesAndOverflows()
        {
            var validHalls = new[] { new Hall("HALA-A") };
            var validClasses = new[] { new WaterClass("PEBBLE-STD", StandardCanisterMl) };
            var validSessions = new[] { new Session("S1", "HALA-A", "PEBBLE-STD", 1000L) };

            // Null collections
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets, null, validClasses, validSessions).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets, validHalls, null, validSessions).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets, validHalls, validClasses, null).State);
            Assert.IsFalse(PebbleWater.Evaluate(Pallets, null, validClasses, validSessions).HasPlan);

            // Hall IDs
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                new[] { new Hall(null) }, validClasses, Array.Empty<Session>()).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                new[] { new Hall("   ") }, validClasses, Array.Empty<Session>()).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                new[] { new Hall(" HALA-A") }, validClasses, Array.Empty<Session>()).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                new[] { new Hall("HALA-A ") }, validClasses, Array.Empty<Session>()).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                new[] { new Hall("HALA-A"), new Hall("HALA-A") }, validClasses, Array.Empty<Session>()).State);

            // Class IDs and canister capacities
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                validHalls, new[] { new WaterClass("", StandardCanisterMl) }, Array.Empty<Session>()).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                validHalls, new[] { new WaterClass(" PEBBLE", StandardCanisterMl) }, Array.Empty<Session>()).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                validHalls, new[] { new WaterClass("PEBBLE", 0L) }, Array.Empty<Session>()).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                validHalls, new[] { new WaterClass("PEBBLE", -100L) }, Array.Empty<Session>()).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                validHalls, new[] { new WaterClass("PEBBLE", 100L), new WaterClass("PEBBLE", 200L) }, Array.Empty<Session>()).State);

            // Session IDs, references, and volume ranges
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                validHalls, validClasses, new[] { new Session(" ", "HALA-A", "PEBBLE-STD", 100L) }).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                validHalls, validClasses, new[] { new Session("S1 ", "HALA-A", "PEBBLE-STD", 100L) }).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                validHalls, validClasses, new[]
                {
                    new Session("S1", "HALA-A", "PEBBLE-STD", 100L),
                    new Session("S1", "HALA-A", "PEBBLE-STD", 200L)
                }).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                validHalls, validClasses, new[] { new Session("S1", "UNKNOWN-HALL", "PEBBLE-STD", 100L) }).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                validHalls, validClasses, new[] { new Session("S1", "HALA-A", "UNKNOWN-CLASS", 100L) }).State);
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                validHalls, validClasses, new[] { new Session("S1", "HALA-A", "PEBBLE-STD", -1L) }).State);

            // Overflow on session demand sum inside one (hall, class) group
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                validHalls, validClasses, new[]
                {
                    new Session("S1", "HALA-A", "PEBBLE-STD", long.MaxValue),
                    new Session("S2", "HALA-A", "PEBBLE-STD", 1L)
                }).State);

            // Overflow on rounded-up SuppliedMl (long.MaxValue not divisible by 1000)
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                validHalls, validClasses, new[]
                {
                    new Session("S1", "HALA-A", "PEBBLE-STD", long.MaxValue)
                }).State);

            // Overflow on cross-hall TotalDemandMl
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                new[] { new Hall("HALA-A"), new Hall("HALA-B") },
                new[] { new WaterClass("SINGLE-ML", 1L) },
                new[]
                {
                    new Session("S1", "HALA-A", "SINGLE-ML", long.MaxValue),
                    new Session("S2", "HALA-B", "SINGLE-ML", 1L)
                }).State);

            // Overflow on cross-hall TotalSuppliedMl even though TotalDemandMl is tiny
            Assert.AreEqual(PebbleWater.Status.InvalidData, PebbleWater.Evaluate(Pallets,
                new[] { new Hall("HALA-A"), new Hall("HALA-B") },
                new[] { new WaterClass("MEGA", 5000000000000000000L) },
                new[]
                {
                    new Session("S1", "HALA-A", "MEGA", 1L),
                    new Session("S2", "HALA-B", "MEGA", 1L)
                }).State);

            // Exact long.MaxValue divisible by canister volume succeeds without overflow
            var maxExact = PebbleWater.Evaluate(Pallets,
                validHalls,
                new[] { new WaterClass("MAX-CAN", long.MaxValue) },
                new[] { new Session("S1", "HALA-A", "MAX-CAN", long.MaxValue) });
            Assert.AreEqual(PebbleWater.Status.Complete, maxExact.State);
            Assert.AreEqual(1L, maxExact.TotalCanisters);
            Assert.AreEqual(long.MaxValue, maxExact.TotalSuppliedMl);
            Assert.AreEqual(0L, maxExact.TotalSurplusMl);
        }

        [Test]
        public void RepeatedCallsAndPermutationsAreDeterministicWithoutMutatingInputs()
        {
            var hallsA = new[] { new Hall("hala-low"), new Hall("HALA-CAP"), new Hall("HALA-2") };
            var hallsB = new[] { hallsA[2], hallsA[0], hallsA[1] };
            var classesA = new[]
            {
                new WaterClass("cls-low", StandardCanisterMl),
                new WaterClass("CLS-CAP", ProCanisterMl)
            };
            var classesB = new[] { classesA[1], classesA[0] };
            var sessionsA = new[]
            {
                new Session("S-9", "HALA-CAP", "cls-low", 1200L),
                new Session("S-2", "hala-low", "CLS-CAP", 9000L),
                new Session("S-1", "HALA-CAP", "cls-low", 4100L),
                new Session("S-3", "HALA-2", "CLS-CAP", 1000L)
            };
            var hallsSnapshot = (Hall[])hallsA.Clone();
            var classesSnapshot = (WaterClass[])classesA.Clone();
            var sessionsSnapshot = (Session[])sessionsA.Clone();

            var first = PebbleWater.Evaluate(Pallets, hallsA, classesA, sessionsA);
            var second = PebbleWater.Evaluate(Pallets, hallsA, classesA, sessionsA);
            var permuted = PebbleWater.Evaluate(Pallets, hallsB, classesB, sessionsA);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.State, permuted.State);
            Assert.AreEqual(first.TotalDemandMl, permuted.TotalDemandMl);
            Assert.AreEqual(first.TotalCanisters, permuted.TotalCanisters);
            Assert.AreEqual(first.TotalSuppliedMl, permuted.TotalSuppliedMl);
            Assert.AreEqual(first.TotalSurplusMl, permuted.TotalSurplusMl);

            // Ordinal order: "HALA-2" < "HALA-CAP" < "hala-low"
            Assert.AreEqual("HALA-2", first.ByHall[0].HallId);
            Assert.AreEqual("HALA-CAP", first.ByHall[1].HallId);
            Assert.AreEqual("hala-low", first.ByHall[2].HallId);

            // Ordinal order: "CLS-CAP" < "cls-low"
            Assert.AreEqual("CLS-CAP", first.ByClass[0].ClassId);
            Assert.AreEqual("cls-low", first.ByClass[1].ClassId);

            Assert.AreEqual(first.Allocations.Count, permuted.Allocations.Count);
            for (int i = 0; i < first.Allocations.Count; i++)
            {
                Assert.AreEqual(first.Allocations[i].HallId, permuted.Allocations[i].HallId);
                Assert.AreEqual(first.Allocations[i].ClassId, permuted.Allocations[i].ClassId);
                Assert.AreEqual(first.Allocations[i].DemandMl, permuted.Allocations[i].DemandMl);
                Assert.AreEqual(first.Allocations[i].CanisterCount, permuted.Allocations[i].CanisterCount);
                Assert.AreEqual(first.Allocations[i].SuppliedMl, permuted.Allocations[i].SuppliedMl);
                Assert.AreEqual(first.Allocations[i].SurplusMl, permuted.Allocations[i].SurplusMl);
                CollectionAssert.AreEqual(first.Allocations[i].SessionIds, permuted.Allocations[i].SessionIds);
            }

            // Event order preserved for HALA-CAP / cls-low: S-9 then S-1
            CollectionAssert.AreEqual(new[] { "S-9", "S-1" }, first.ByHall[1].ByClass[0].SessionIds);

            CollectionAssert.AreEqual(hallsSnapshot, hallsA);
            CollectionAssert.AreEqual(classesSnapshot, classesA);
            CollectionAssert.AreEqual(sessionsSnapshot, sessionsA);
        }
    }
}
