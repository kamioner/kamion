using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MarketToolCrateSlots;

namespace Game.Tests.EditMode
{
    // B-10307: fikcyjne dane scenariusza jarmarku bożonarodzeniowego na Podlasiu.
    // Masa w g, wymiary w mm. Wszystkie liczby są WORKING_VALUE.
    public sealed class B10307Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static List<Pallet> TypicalPallets() => new List<Pallet>
        {
            new Pallet("PAL-B", 24000L, 90000L), // WORKING_VALUE: 24 kg tara, 90 kg brutto max
            new Pallet("PAL-A", 25000L, 100000L) // WORKING_VALUE: 25 kg tara, 100 kg brutto max
        };

        static List<Slot> TypicalSlots() => new List<Slot>
        {
            // wewn. 600 x 400 x 300 mm, tara 2000 g
            new Slot("SLOT-A1", "PAL-A", 620L, 420L, 315L, 10L, 15L, 0L, 2000L),
            // wewn. 400 x 300 x 250 mm, tara 1500 g
            new Slot("SLOT-A2", "PAL-A", 420L, 320L, 265L, 10L, 15L, 0L, 1500L),
            // wewn. 500 x 350 x 220 mm, tara 1000 g (ścianka 12, dno 10, pokrywa 10)
            new Slot("SLOT-B1", "PAL-B", 524L, 374L, 240L, 12L, 10L, 10L, 1000L)
        };

        static List<ToolCrate> TypicalCrates() => new List<ToolCrate>
        {
            new ToolCrate("CR-1", 600L, 400L, 300L, 35000L), // dokładnie na styk w SLOT-A1
            new ToolCrate("CR-2", 399L, 299L, 249L, 36500L), // 1 mm luzu w SLOT-A2
            new ToolCrate("CR-3", 350L, 500L, 200L, 65000L, allowRotate90: true), // pasuje po obrocie 90° w SLOT-B1
            new ToolCrate("CR-SPARE", 200L, 200L, 100L, 5000L) // nieprzydzielona skrzynka zapasowa
        };

        static List<Assignment> TypicalAssignments() => new List<Assignment>
        {
            new Assignment("CR-3", "SLOT-B1"),
            new Assignment("CR-1", "SLOT-A1"),
            new Assignment("CR-2", "SLOT-A2")
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Evaluate(null, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Result);

            var unknownFlag = Evaluate((CargoFit.Feature)8, TypicalPallets(), TypicalSlots(), TypicalCrates(), TypicalAssignments());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Result);

            var incompatibleNone = Evaluate(CargoFit.Feature.None, TypicalPallets(), TypicalSlots(), TypicalCrates(), TypicalAssignments());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleNone.Status);
            Assert.IsNull(incompatibleNone.Result);

            var incompatibleRef = Evaluate(CargoFit.Feature.Refrigeration, TypicalPallets(), TypicalSlots(), TypicalCrates(), TypicalAssignments());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRef.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleRef.Status);
            Assert.IsNull(incompatibleRef.Result);

            // Zgodny CargoFit z dodatkową flagą przechodzi do walidacji (tu celowo błędne dane).
            var compatibleThenInvalid = Evaluate(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                TypicalPallets(), null, TypicalCrates(), TypicalAssignments());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleThenInvalid.Fit);
            Assert.AreEqual(Outcome.InvalidData, compatibleThenInvalid.Status);
            Assert.IsNull(compatibleThenInvalid.Result);
        }

        [Test]
        public void EvaluatesTypicalScenarioExactly()
        {
            var eval = Evaluate(Pallets, TypicalPallets(), TypicalSlots(), TypicalCrates(), TypicalAssignments());
            Assert.AreEqual(CargoFit.Verdict.Compatible, eval.Fit);
            Assert.AreEqual(Outcome.Valid, eval.Status);
            Assert.IsNotNull(eval.Result);

            Report r = eval.Result;
            Assert.AreEqual(0, r.Violations.Count);
            Assert.AreEqual(3, r.SlotGeometries.Count);

            // Geometria wewnętrzna posortowana po SlotId ordinal.
            Assert.AreEqual("SLOT-A1", r.SlotGeometries[0].SlotId);
            Assert.AreEqual(600L, r.SlotGeometries[0].InnerLengthMm);
            Assert.AreEqual(400L, r.SlotGeometries[0].InnerWidthMm);
            Assert.AreEqual(300L, r.SlotGeometries[0].InnerHeightMm);
            Assert.AreEqual("SLOT-A2", r.SlotGeometries[1].SlotId);
            Assert.AreEqual(400L, r.SlotGeometries[1].InnerLengthMm);
            Assert.AreEqual(300L, r.SlotGeometries[1].InnerWidthMm);
            Assert.AreEqual(250L, r.SlotGeometries[1].InnerHeightMm);
            Assert.AreEqual("SLOT-B1", r.SlotGeometries[2].SlotId);
            Assert.AreEqual(500L, r.SlotGeometries[2].InnerLengthMm);
            Assert.AreEqual(350L, r.SlotGeometries[2].InnerWidthMm);
            Assert.AreEqual(220L, r.SlotGeometries[2].InnerHeightMm);

            // Kolejność zdarzeń w Placements zachowana z wejścia (CR-3, CR-1, CR-2).
            Assert.AreEqual(3, r.Placements.Count);
            Assert.AreEqual("CR-3", r.Placements[0].CrateId);
            Assert.AreEqual(0, r.Placements[0].EventIndex);
            Assert.IsTrue(r.Placements[0].Rotated90);
            Assert.AreEqual("CR-1", r.Placements[1].CrateId);
            Assert.AreEqual(1, r.Placements[1].EventIndex);
            Assert.IsFalse(r.Placements[1].Rotated90);
            Assert.AreEqual("CR-2", r.Placements[2].CrateId);
            Assert.AreEqual(2, r.Placements[2].EventIndex);
            Assert.IsFalse(r.Placements[2].Rotated90);

            // Palety w kolejności ID ordinal: PAL-A przed PAL-B.
            Assert.AreEqual(2, r.Pallets.Count);
            Assert.AreEqual("PAL-A", r.Pallets[0].PalletId);
            Assert.AreEqual(25000L, r.Pallets[0].PalletTareMassG);
            Assert.AreEqual(3500L, r.Pallets[0].SlotsTareMassG);
            Assert.AreEqual(71500L, r.Pallets[0].CratesMassG);
            Assert.AreEqual(100000L, r.Pallets[0].GrossMassG); // dokładnie na limicie
            Assert.AreEqual(100000L, r.Pallets[0].MaxGrossMassG);
            Assert.AreEqual(0L, r.Pallets[0].OverweightG);
            Assert.AreEqual(2, r.Pallets[0].AssignedCrateCount);
            Assert.IsFalse(r.Pallets[0].HasMassOverflow);
            Assert.IsFalse(r.Pallets[0].IsOverweight);

            Assert.AreEqual("PAL-B", r.Pallets[1].PalletId);
            Assert.AreEqual(24000L, r.Pallets[1].PalletTareMassG);
            Assert.AreEqual(1000L, r.Pallets[1].SlotsTareMassG);
            Assert.AreEqual(65000L, r.Pallets[1].CratesMassG);
            Assert.AreEqual(90000L, r.Pallets[1].GrossMassG); // dokładnie na limicie
            Assert.AreEqual(0L, r.Pallets[1].OverweightG);
            Assert.AreEqual(1, r.Pallets[1].AssignedCrateCount);
            Assert.IsFalse(r.Pallets[1].IsOverweight);

            // Nieprzydzielona skrzynka zapasowa.
            Assert.AreEqual(1, r.UnassignedCrateIds.Count);
            Assert.AreEqual("CR-SPARE", r.UnassignedCrateIds[0]);
        }

        [Test]
        public void BoundaryTareCausesOverweightWhenAllCratesFitByDimensions()
        {
            // Próba graniczna: każda skrzynka pasuje dokładnie wymiarami wewnętrznymi,
            // suma mas samych skrzynek (75 000 g) mieści się pod limitem 100 000 g,
            // ale łączna tara palety i przegródek (25 000 + 2 000 + 1 500 + 1 500 = 30 000 g)
            // podnosi masę brutto do 105 000 g (+5 000 g).
            var pallets = new[] { new Pallet("PAL-1", 25000L, 100000L) };
            var slots = new[]
            {
                new Slot("SLOT-1A", "PAL-1", 620L, 420L, 315L, 10L, 15L, 0L, 2000L),
                new Slot("SLOT-1B", "PAL-1", 420L, 320L, 265L, 10L, 15L, 0L, 1500L),
                new Slot("SLOT-1C", "PAL-1", 420L, 320L, 215L, 10L, 15L, 0L, 1500L)
            };
            var crates = new[]
            {
                new ToolCrate("CR-1", 600L, 400L, 300L, 30000L),
                new ToolCrate("CR-2", 400L, 300L, 250L, 25000L),
                new ToolCrate("CR-3", 400L, 300L, 200L, 20000L)
            };
            var assignments = new[]
            {
                new Assignment("CR-1", "SLOT-1A"),
                new Assignment("CR-2", "SLOT-1B"),
                new Assignment("CR-3", "SLOT-1C")
            };

            var eval = Evaluate(Pallets, pallets, slots, crates, assignments);
            Assert.AreEqual(CargoFit.Verdict.Compatible, eval.Fit);
            Assert.AreEqual(Outcome.Infeasible, eval.Status);
            Assert.IsNotNull(eval.Result);
            Assert.AreEqual(1, eval.Result.Violations.Count);

            Violation v = eval.Result.Violations[0];
            Assert.AreEqual(ViolationKind.PalletOverweight, v.Kind);
            Assert.AreEqual("PAL-1", v.PalletId);
            Assert.IsNull(v.SlotId);
            Assert.IsNull(v.CrateId);
            Assert.IsNull(v.EventIndex);
            Assert.AreEqual(105000L, v.ActualValue);
            Assert.AreEqual(100000L, v.LimitValue);
            Assert.AreEqual(5000L, v.ExcessValue);

            PalletSummary p = eval.Result.Pallets[0];
            Assert.AreEqual(25000L, p.PalletTareMassG);
            Assert.AreEqual(5000L, p.SlotsTareMassG);
            Assert.AreEqual(75000L, p.CratesMassG);
            Assert.AreEqual(105000L, p.GrossMassG);
            Assert.AreEqual(5000L, p.OverweightG);
            Assert.IsTrue(p.IsOverweight);
            Assert.IsFalse(p.HasMassOverflow);

            // Granica 1 g: limit 104 999 g (+1 g) vs 105 000 g (Valid).
            var oneGramOver = Evaluate(Pallets, new[] { new Pallet("PAL-1", 25000L, 104999L) }, slots, crates, assignments);
            Assert.AreEqual(Outcome.Infeasible, oneGramOver.Status);
            Assert.AreEqual(1L, oneGramOver.Result.Violations[0].ExcessValue);

            var exactLimit = Evaluate(Pallets, new[] { new Pallet("PAL-1", 25000L, 105000L) }, slots, crates, assignments);
            Assert.AreEqual(Outcome.Valid, exactLimit.Status);
            Assert.AreEqual(0, exactLimit.Result.Violations.Count);
        }

        [Test]
        public void CollectsAllViolationsWithIdsAndPreservesEventOrder()
        {
            var pallets = new[]
            {
                new Pallet("pal-z", 10000L, 30000L),
                new Pallet("PAL-a", 10000L, 20000L)
            };
            var slots = new[]
            {
                // wewn. 400 x 300 x 200 (zewn. 420 x 320 x 220, ścianka 10, dno 10, pokrywa 10)
                new Slot("S-1", "PAL-a", 420L, 320L, 220L, 10L, 10L, 10L, 2000L),
                // wewn. 300 x 200 x 150
                new Slot("S-2", "pal-z", 320L, 220L, 160L, 10L, 10L, 0L, 1000L)
            };
            var crates = new[]
            {
                // CR-wall: 410 <= outer 420, ale > inner 400 (naruszenie przez ściankę!)
                new ToolCrate("CR-wall", 410L, 300L, 200L, 15000L),
                // CR-multi: przekracza szerokość i wysokość oraz zajmuje już zajęty S-1
                new ToolCrate("CR-multi", 390L, 305L, 212L, 5000L),
                // CR-z: zezwala na obrót, ale nie mieści się w żadnej orientacji (mniejsze przekroczenie po obrocie: 20 vs 120? sprawdzimy!)
                // Normal: (190-300=0) + (320-200=120) = 120; Rotated90: (320-300=20) + (190-200=0) = 20
                new ToolCrate("CR-rot-fail", 190L, 320L, 150L, 25000L, allowRotate90: true)
            };
            var assignments = new[]
            {
                new Assignment("CR-wall", "S-1"),
                new Assignment("CR-multi", "S-1"),
                new Assignment("CR-rot-fail", "S-2")
            };

            var eval = Evaluate(Pallets, pallets, slots, crates, assignments);
            Assert.AreEqual(Outcome.Infeasible, eval.Status);

            var v = eval.Result.Violations;
            Assert.AreEqual(7, v.Count);

            // Zdarzenie 0: CR-wall przekracza długość S-1
            Assert.AreEqual(ViolationKind.LengthExceeded, v[0].Kind);
            Assert.AreEqual("PAL-a", v[0].PalletId);
            Assert.AreEqual("S-1", v[0].SlotId);
            Assert.AreEqual("CR-wall", v[0].CrateId);
            Assert.AreEqual(0, v[0].EventIndex);
            Assert.AreEqual(410L, v[0].ActualValue);
            Assert.AreEqual(400L, v[0].LimitValue);
            Assert.AreEqual(10L, v[0].ExcessValue);

            // Zdarzenie 1: CR-multi zajmuje zajęty S-1 + przekracza szerokość i wysokość
            Assert.AreEqual(ViolationKind.SlotOccupied, v[1].Kind);
            Assert.AreEqual("S-1", v[1].SlotId);
            Assert.AreEqual("CR-multi", v[1].CrateId);
            Assert.AreEqual(1, v[1].EventIndex);

            Assert.AreEqual(ViolationKind.WidthExceeded, v[2].Kind);
            Assert.AreEqual("CR-multi", v[2].CrateId);
            Assert.AreEqual(5L, v[2].ExcessValue);

            Assert.AreEqual(ViolationKind.HeightExceeded, v[3].Kind);
            Assert.AreEqual("CR-multi", v[3].CrateId);
            Assert.AreEqual(12L, v[3].ExcessValue);

            // Zdarzenie 2: CR-rot-fail (wybrano orientację rotated90 z mniejszym łącznym przekroczeniem 20 mm)
            Assert.AreEqual(ViolationKind.LengthExceeded, v[4].Kind);
            Assert.AreEqual("S-2", v[4].SlotId);
            Assert.AreEqual("CR-rot-fail", v[4].CrateId);
            Assert.AreEqual(2, v[4].EventIndex);
            Assert.AreEqual(320L, v[4].ActualValue);
            Assert.AreEqual(300L, v[4].LimitValue);
            Assert.AreEqual(20L, v[4].ExcessValue);
            Assert.IsTrue(eval.Result.Placements[2].Rotated90);

            // Przeciążenia palet w kolejności ID ordinal: 'PAL-a' przed 'pal-z'
            Assert.AreEqual(ViolationKind.PalletOverweight, v[5].Kind);
            Assert.AreEqual("PAL-a", v[5].PalletId);
            Assert.AreEqual(32000L, v[5].ActualValue); // 10000 + 2000 + 15000 + 5000
            Assert.AreEqual(12000L, v[5].ExcessValue);

            Assert.AreEqual(ViolationKind.PalletOverweight, v[6].Kind);
            Assert.AreEqual("pal-z", v[6].PalletId);
            Assert.AreEqual(36000L, v[6].ActualValue); // 10000 + 1000 + 25000
            Assert.AreEqual(6000L, v[6].ExcessValue);
        }

        [Test]
        public void HandlesMassOverflowWithoutThrowing()
        {
            var pallets = new[] { new Pallet("PAL-OVF", long.MaxValue - 10L, long.MaxValue) };
            var slots = new[] { new Slot("S-1", "PAL-OVF", 500L, 500L, 500L, 10L, 10L, 0L, 5L) };
            var crates = new[] { new ToolCrate("C-1", 400L, 400L, 400L, 20L) };
            var assignments = new[] { new Assignment("C-1", "S-1") };

            var eval = Evaluate(Pallets, pallets, slots, crates, assignments);
            Assert.AreEqual(CargoFit.Verdict.Compatible, eval.Fit);
            Assert.AreEqual(Outcome.Infeasible, eval.Status);
            Assert.AreEqual(1, eval.Result.Violations.Count);
            Assert.AreEqual(ViolationKind.MassOverflow, eval.Result.Violations[0].Kind);
            Assert.AreEqual("PAL-OVF", eval.Result.Violations[0].PalletId);
            Assert.IsNull(eval.Result.Violations[0].ActualValue);
            Assert.IsTrue(eval.Result.Pallets[0].HasMassOverflow);
            Assert.IsTrue(eval.Result.Pallets[0].IsOverweight);
            Assert.IsNull(eval.Result.Pallets[0].GrossMassG);

            // Przepełnienie sumy tary przegródek.
            var slotTareOverflow = Evaluate(
                Pallets,
                new[] { new Pallet("PAL-ST", 0L, long.MaxValue) },
                new[]
                {
                    new Slot("S-1", "PAL-ST", 100L, 100L, 100L, 0L, 0L, 0L, long.MaxValue),
                    new Slot("S-2", "PAL-ST", 100L, 100L, 100L, 0L, 0L, 0L, 1L)
                },
                Array.Empty<ToolCrate>(),
                Array.Empty<Assignment>());
            Assert.AreEqual(Outcome.Infeasible, slotTareOverflow.Status);
            Assert.AreEqual(ViolationKind.MassOverflow, slotTareOverflow.Result.Violations[0].Kind);
            Assert.IsNull(slotTareOverflow.Result.Pallets[0].SlotsTareMassG);
        }

        [Test]
        public void RejectsInvalidDataAndBadWallGeometry()
        {
            var p = TypicalPallets();
            var s = TypicalSlots();
            var c = TypicalCrates();
            var a = TypicalAssignments();

            // Null kolekcje
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, null, s, c, a).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, p, null, c, a).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, p, s, null, a).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, p, s, c, null).Status);

            // Niepoprawne / nieprzycięte / zduplikowane ID
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { new Pallet(" ", 0L, 100L) }, Array.Empty<Slot>(), Array.Empty<ToolCrate>(), Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { new Pallet("PAL-A ", 0L, 100L) }, Array.Empty<Slot>(), Array.Empty<ToolCrate>(), Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { new Pallet("P1", 0L, 100L), new Pallet("P1", 0L, 200L) }, Array.Empty<Slot>(), Array.Empty<ToolCrate>(), Array.Empty<Assignment>()).Status);

            // Zakresy palety
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { new Pallet("P1", -1L, 100L) }, Array.Empty<Slot>(), Array.Empty<ToolCrate>(), Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { new Pallet("P1", 0L, 0L) }, Array.Empty<Slot>(), Array.Empty<ToolCrate>(), Array.Empty<Assignment>()).Status);

            // Złe odwołanie i ścianki zjadające całe wnętrze przegródki
            var onePallet = new[] { new Pallet("P1", 0L, 1000L) };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, onePallet, new[] { new Slot("S1", "MISSING", 100L, 100L, 100L, 10L) }, Array.Empty<ToolCrate>(), Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, onePallet, new[] { new Slot("S1", "P1", 100L, 100L, 100L, 50L) }, Array.Empty<ToolCrate>(), Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, onePallet, new[] { new Slot("S1", "P1", 100L, 100L, 100L, 10L, 60L, 40L) }, Array.Empty<ToolCrate>(), Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, onePallet, new[] { new Slot("S1", "P1", 100L, 100L, 100L, 10L, long.MaxValue, 1L) }, Array.Empty<ToolCrate>(), Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, onePallet, new[] { new Slot("S1", "P1", 100L, 100L, 100L, -1L) }, Array.Empty<ToolCrate>(), Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, onePallet, new[] { new Slot("S1", "P1", 100L, 100L, 100L, 0L, 0L, 0L, -1L) }, Array.Empty<ToolCrate>(), Array.Empty<Assignment>()).Status);

            // Zła skrzynka i duplikat przydziału tej samej skrzynki
            var oneSlot = new[] { new Slot("S1", "P1", 100L, 100L, 100L, 0L) };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, onePallet, oneSlot, new[] { new ToolCrate("C1", 0L, 10L, 10L, 10L) }, Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, onePallet, oneSlot, new[] { new ToolCrate("C1", 10L, 10L, 10L, -1L) }, Array.Empty<Assignment>()).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, onePallet, oneSlot, new[] { new ToolCrate("C1", 10L, 10L, 10L, 10L) }, new[] { new Assignment("UNKNOWN", "S1") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, onePallet, oneSlot, new[] { new ToolCrate("C1", 10L, 10L, 10L, 10L) }, new[] { new Assignment("C1", "UNKNOWN") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, onePallet, oneSlot, new[] { new ToolCrate("C1", 10L, 10L, 10L, 10L) }, new[] { new Assignment("C1", "S1"), new Assignment("C1", "S1") }).Status);
        }

        [Test]
        public void HandlesEmptyAssignmentAndTareOnlyOverweight()
        {
            var pallets = new[] { new Pallet("PAL-HEAVY-TARE", 30000L, 25000L) };
            var emptyOver = Evaluate(Pallets, pallets, Array.Empty<Slot>(), Array.Empty<ToolCrate>(), Array.Empty<Assignment>());
            Assert.AreEqual(Outcome.Infeasible, emptyOver.Status);
            Assert.AreEqual(1, emptyOver.Result.Violations.Count);
            Assert.AreEqual(ViolationKind.PalletOverweight, emptyOver.Result.Violations[0].Kind);
            Assert.AreEqual(5000L, emptyOver.Result.Violations[0].ExcessValue);

            var allEmpty = Evaluate(Pallets, Array.Empty<Pallet>(), Array.Empty<Slot>(), Array.Empty<ToolCrate>(), Array.Empty<Assignment>());
            Assert.AreEqual(Outcome.Valid, allEmpty.Status);
            Assert.AreEqual(0, allEmpty.Result.Violations.Count);
            Assert.AreEqual(0, allEmpty.Result.Pallets.Count);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var pallets = TypicalPallets();
            var slots = TypicalSlots();
            var crates = TypicalCrates();
            var assignments = TypicalAssignments();

            var pSnap = new List<Pallet>(pallets);
            var sSnap = new List<Slot>(slots);
            var cSnap = new List<ToolCrate>(crates);
            var aSnap = new List<Assignment>(assignments);

            var first = Evaluate(Pallets, pallets, slots, crates, assignments);
            var second = Evaluate(Pallets, pallets, slots, crates, assignments);

            Assert.AreEqual(Outcome.Valid, first.Status);
            Assert.AreEqual(Outcome.Valid, second.Status);
            Assert.AreEqual(first.Result.Violations.Count, second.Result.Violations.Count);
            Assert.AreEqual(first.Result.Placements.Count, second.Result.Placements.Count);
            for (int i = 0; i < first.Result.Placements.Count; i++)
            {
                Assert.AreEqual(first.Result.Placements[i].CrateId, second.Result.Placements[i].CrateId);
                Assert.AreEqual(first.Result.Placements[i].SlotId, second.Result.Placements[i].SlotId);
                Assert.AreEqual(first.Result.Placements[i].Rotated90, second.Result.Placements[i].Rotated90);
            }
            for (int i = 0; i < first.Result.Pallets.Count; i++)
                Assert.AreEqual(first.Result.Pallets[i].GrossMassG, second.Result.Pallets[i].GrossMassG);

            Assert.AreEqual(pSnap.Count, pallets.Count);
            for (int i = 0; i < pallets.Count; i++)
                Assert.AreEqual(pSnap[i].Id, pallets[i].Id);
            Assert.AreEqual(sSnap.Count, slots.Count);
            for (int i = 0; i < slots.Count; i++)
                Assert.AreEqual(sSnap[i].Id, slots[i].Id);
            Assert.AreEqual(cSnap.Count, crates.Count);
            for (int i = 0; i < crates.Count; i++)
                Assert.AreEqual(cSnap[i].Id, crates[i].Id);
            Assert.AreEqual(aSnap.Count, assignments.Count);
            for (int i = 0; i < assignments.Count; i++)
                Assert.AreEqual(aSnap[i].CrateId, assignments[i].CrateId);
        }
    }
}
