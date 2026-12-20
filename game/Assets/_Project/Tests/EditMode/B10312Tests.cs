using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MarketSpareTrees;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // B-10312 · MarketSpareTrees — WORKING_VALUE: fikcyjny scenariusz objazdu po
    // zapasowe choinki na jarmark bożonarodzeniowy na Podlasiu.
    // Czas w ciągłych minutach symulacji (np. 480 = 08:00), dystanse w mm.
    public sealed class B10312Tests
    {
        const Feature Pallets = Feature.Pallets;
        const string TargetClass = "H200-240";

        static Stock S(string heightClass, long count) => new Stock(heightClass, count);
        static Leg L(long distanceMm, long minutes) => new Leg(distanceMm, minutes);

        static Warehouse W(
            string id,
            long openMinute,
            long closeMinute,
            long issueMinutes,
            long outboundMm,
            long outboundMin,
            long returnMm,
            long returnMin,
            params Stock[] stock) =>
            new Warehouse(id, openMinute, closeMinute, issueMinutes, L(outboundMm, outboundMin), L(returnMm, returnMin), stock);

        // Typowy zestaw 4 magazynów (kolejność wejścia celowo nieposortowana po ID).
        // start = 480 (08:00), deadline = 600 (10:00), potrzeba 12 szt. klasy H200-240.
        static IReadOnlyList<Warehouse> TypicalWarehouses() => new[]
        {
            // M-D: najkrótszy (18 km), ale nie zdąży wrócić (480+50=530, wydanie 30 -> 560, powrót 45 -> 605 > 600).
            W("M-D", 480L, 1080L, 30L, 9000000L, 50L, 9000000L, 45L, S(TargetClass, 20L)),
            // M-B: za mało sztuk (11 < 12) mimo dobrej trasy -> NoStock.
            W("M-B", 480L, 1080L, 10L, 6000000L, 15L, 6000000L, 15L, S(TargetClass, 11L), S("H160-200", 40L)),
            // M-C: szybszy powrót (550), ale dłuższy dystans (28 km).
            W("M-C", 480L, 1080L, 15L, 14000000L, 25L, 14000000L, 30L, S(TargetClass, 15L)),
            // M-A: wymaga 15 min czekania na otwarcie (arr=500, open=515), dystans 24 km, powrót 585 <= 600 -> WYGRYWA.
            W("M-A", 515L, 1080L, 20L, 12000000L, 20L, 12000000L, 50L, S(TargetClass, 12L), S("H240-280", 5L)),
        };

        [Test]
        public void TypicalExactSelectionShortestDistanceAndBothLegs()
        {
            var result = Plan(Pallets, TargetClass, 12L, 480L, 600L, TypicalWarehouses());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.OnTime, result.Status);
            Assert.IsNull(result.ErrorCode);
            Assert.IsTrue(result.HasSelection);
            Assert.IsTrue(result.Best.HasValue);

            Trip best = result.Best.Value;
            Assert.AreEqual("M-A", best.WarehouseId);
            Assert.AreEqual(12L, best.AvailableCount);
            Assert.AreEqual(24000000L, best.TotalDistanceMm);
            Assert.AreEqual(500L, best.ArrivalMinute);
            Assert.AreEqual(515L, best.ServiceStartMinute);
            Assert.AreEqual(15L, best.WaitMinutes);
            Assert.AreEqual(535L, best.IssueEndMinute);
            Assert.AreEqual(585L, best.ReturnMinute);

            // Kolejność wariantów zachowuje kolejność wejścia: M-D, M-B, M-C, M-A.
            Assert.AreEqual(4, result.Variants.Count);
            Assert.AreEqual("M-D", result.Variants[0].Details.WarehouseId);
            Assert.AreEqual(VariantStatus.Late, result.Variants[0].Status);
            Assert.AreEqual(605L, result.Variants[0].Details.ReturnMinute);

            Assert.AreEqual("M-B", result.Variants[1].Details.WarehouseId);
            Assert.AreEqual(VariantStatus.NoStock, result.Variants[1].Status);
            Assert.AreEqual(11L, result.Variants[1].Details.AvailableCount);

            Assert.AreEqual("M-C", result.Variants[2].Details.WarehouseId);
            Assert.AreEqual(VariantStatus.OnTime, result.Variants[2].Status);
            Assert.AreEqual(550L, result.Variants[2].Details.ReturnMinute);

            Assert.AreEqual("M-A", result.Variants[3].Details.WarehouseId);
            Assert.AreEqual(VariantStatus.OnTime, result.Variants[3].Status);
            Assert.AreEqual(best, result.Variants[3].Details);
        }

        [Test]
        public void BoundaryWarehouseWithStockOpensTooLateForReturn()
        {
            // Próba graniczna z karty: magazyn z zapasem otwiera się 1 min za późno na powrót do terminu.
            // start=480, outbound=20 -> arr=500; open=560 -> wait=60; issue=15 -> end=575; return=26 -> 601 > 600.
            var lateWarehouse = new[]
            {
                W("M-LATE", 560L, 1080L, 15L, 12000000L, 20L, 12000000L, 26L, S(TargetClass, 30L))
            };
            var lateResult = Plan(Pallets, TargetClass, 10L, 480L, 600L, lateWarehouse);

            Assert.AreEqual(CargoFit.Verdict.Compatible, lateResult.Fit);
            Assert.AreEqual(Outcome.TooLate, lateResult.Status);
            Assert.IsFalse(lateResult.HasSelection);
            Assert.IsFalse(lateResult.Best.HasValue);
            Assert.AreEqual(1, lateResult.Variants.Count);
            Assert.AreEqual(VariantStatus.Late, lateResult.Variants[0].Status);
            Assert.AreEqual(500L, lateResult.Variants[0].Details.ArrivalMinute);
            Assert.AreEqual(560L, lateResult.Variants[0].Details.ServiceStartMinute);
            Assert.AreEqual(60L, lateResult.Variants[0].Details.WaitMinutes);
            Assert.AreEqual(575L, lateResult.Variants[0].Details.IssueEndMinute);
            Assert.AreEqual(601L, lateResult.Variants[0].Details.ReturnMinute);

            // Otwarcie 1 min wcześniej (559): powrót dokładnie w terminie 600 -> OnTime.
            var exactWarehouse = new[]
            {
                W("M-EXACT", 559L, 1080L, 15L, 12000000L, 20L, 12000000L, 26L, S(TargetClass, 30L))
            };
            var exactResult = Plan(Pallets, TargetClass, 10L, 480L, 600L, exactWarehouse);

            Assert.AreEqual(Outcome.OnTime, exactResult.Status);
            Assert.IsTrue(exactResult.HasSelection);
            Assert.AreEqual(559L, exactResult.Best.Value.ServiceStartMinute);
            Assert.AreEqual(59L, exactResult.Best.Value.WaitMinutes);
            Assert.AreEqual(574L, exactResult.Best.Value.IssueEndMinute);
            Assert.AreEqual(600L, exactResult.Best.Value.ReturnMinute);
        }

        [Test]
        public void OpeningWindowBoundariesHalfOpenAndIssueEnd()
        {
            // [OpenMinute, CloseMinute): wydanie kończy się dokładnie o CloseMinute (520) -> OnTime.
            var atClose = Plan(Pallets, TargetClass, 5L, 480L, 700L, new[]
            {
                W("M-CLOSE-OK", 480L, 520L, 20L, 5000000L, 20L, 5000000L, 30L, S(TargetClass, 5L))
            });
            Assert.AreEqual(Outcome.OnTime, atClose.Status);
            Assert.AreEqual(520L, atClose.Best.Value.IssueEndMinute);
            Assert.AreEqual(550L, atClose.Best.Value.ReturnMinute);
            Assert.AreEqual(0L, atClose.Best.Value.WaitMinutes);

            // Wydanie kończy się 1 min po CloseMinute (521 > 520) -> TooLate / MissedWindow.
            var pastClose = Plan(Pallets, TargetClass, 5L, 480L, 700L, new[]
            {
                W("M-CLOSE-MISS", 480L, 520L, 21L, 5000000L, 20L, 5000000L, 30L, S(TargetClass, 5L))
            });
            Assert.AreEqual(Outcome.TooLate, pastClose.Status);
            Assert.AreEqual(VariantStatus.MissedWindow, pastClose.Variants[0].Status);

            // Półotwarty koniec: przyjazd dokładnie o CloseMinute przy zerowym czasie wydania -> MissedWindow.
            var arriveAtClose = Plan(Pallets, TargetClass, 5L, 480L, 700L, new[]
            {
                W("M-AT-CLOSE", 480L, 500L, 0L, 5000000L, 20L, 5000000L, 10L, S(TargetClass, 5L))
            });
            Assert.AreEqual(Outcome.TooLate, arriveAtClose.Status);
            Assert.AreEqual(VariantStatus.MissedWindow, arriveAtClose.Variants[0].Status);

            // Przyjazd dokładnie w OpenMinute -> bez oczekiwania (WaitMinutes == 0).
            var arriveAtOpen = Plan(Pallets, TargetClass, 5L, 480L, 700L, new[]
            {
                W("M-AT-OPEN", 500L, 600L, 10L, 5000000L, 20L, 5000000L, 10L, S(TargetClass, 5L))
            });
            Assert.AreEqual(Outcome.OnTime, arriveAtOpen.Status);
            Assert.AreEqual(0L, arriveAtOpen.Best.Value.WaitMinutes);
            Assert.AreEqual(500L, arriveAtOpen.Best.Value.ServiceStartMinute);
        }

        [Test]
        public void TieBreakingByEarliestReturnThenOrdinalId()
        {
            // Ten sam dystans (20 km): M-SLOW zwraca o 540, M-FAST o 530 -> wygrywa M-FAST.
            var byReturn = Plan(Pallets, TargetClass, 5L, 480L, 600L, new[]
            {
                W("M-A-SLOW", 480L, 1080L, 20L, 10000000L, 20L, 10000000L, 20L, S(TargetClass, 10L)),
                W("M-Z-FAST", 480L, 1080L, 10L, 10000000L, 20L, 10000000L, 20L, S(TargetClass, 10L)),
            });
            Assert.AreEqual(Outcome.OnTime, byReturn.Status);
            Assert.AreEqual("M-Z-FAST", byReturn.Best.Value.WarehouseId);
            Assert.AreEqual(530L, byReturn.Best.Value.ReturnMinute);

            // Ten sam dystans i powrót (530): wygrywa mniejszy ID ordinal ("M-B" < "M-a" < "M-b").
            var byOrdinal = Plan(Pallets, TargetClass, 5L, 480L, 600L, new[]
            {
                W("M-b", 480L, 1080L, 10L, 10000000L, 20L, 10000000L, 20L, S(TargetClass, 10L)),
                W("M-a", 480L, 1080L, 10L, 10000000L, 20L, 10000000L, 20L, S(TargetClass, 10L)),
                W("M-B", 480L, 1080L, 10L, 10000000L, 20L, 10000000L, 20L, S(TargetClass, 10L)),
            });
            Assert.AreEqual(Outcome.OnTime, byOrdinal.Status);
            Assert.AreEqual("M-B", byOrdinal.Best.Value.WarehouseId);
        }

        [Test]
        public void DistinguishesNoStockFromTooLate()
        {
            // Pusta lista magazynów -> NoStock.
            var empty = Plan(Pallets, TargetClass, 5L, 480L, 600L, new Warehouse[0]);
            Assert.AreEqual(Outcome.NoStock, empty.Status);
            Assert.IsFalse(empty.HasSelection);
            Assert.AreEqual(0, empty.Variants.Count);

            // Magazyny mają inną klasę wysokości lub za mało sztuk (albo 0) -> NoStock.
            var noStock = Plan(Pallets, TargetClass, 5L, 480L, 600L, new[]
            {
                W("M-OTHER", 480L, 1080L, 5L, 1000000L, 5L, 1000000L, 5L, S("H160-200", 50L)),
                W("M-ZERO", 480L, 1080L, 5L, 1000000L, 5L, 1000000L, 5L, S(TargetClass, 0L)),
                W("M-SHORT", 480L, 1080L, 5L, 1000000L, 5L, 1000000L, 5L, S(TargetClass, 4L)),
            });
            Assert.AreEqual(Outcome.NoStock, noStock.Status);
            Assert.IsFalse(noStock.HasSelection);
            Assert.AreEqual(3, noStock.Variants.Count);

            // Gdy choć jeden magazyn ma zapas, ale się spóźnia -> TooLate (a nie NoStock).
            var tooLate = Plan(Pallets, TargetClass, 5L, 480L, 500L, new[]
            {
                W("M-NO-STOCK", 480L, 1080L, 5L, 1000000L, 5L, 1000000L, 5L, S("H160-200", 50L)),
                W("M-STOCK-LATE", 480L, 1080L, 5L, 5000000L, 15L, 5000000L, 15L, S(TargetClass, 5L)),
            });
            Assert.AreEqual(Outcome.TooLate, tooLate.Status);
            Assert.AreEqual(VariantStatus.NoStock, tooLate.Variants[0].Status);
            Assert.AreEqual(VariantStatus.Late, tooLate.Variants[1].Status);
        }

        [Test]
        public void CargoFitVerdictsCheckedBeforeValidation()
        {
            // Unknown: deklaracja null.
            var unknownNull = Plan(null, null, -1L, -10L, -20L, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.Blocked, unknownNull.Status);
            Assert.IsFalse(unknownNull.HasSelection);
            Assert.IsFalse(unknownNull.Best.HasValue);
            Assert.AreEqual(0, unknownNull.Variants.Count);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);

            // Unknown: nieznany bit flagi.
            var unknownBit = Plan((Feature)8, null, -1L, -10L, -20L, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBit.Fit);
            Assert.AreEqual(Outcome.Blocked, unknownBit.Status);
            Assert.IsFalse(unknownBit.Best.HasValue);
            Assert.AreEqual(0, unknownBit.Variants.Count);

            // Incompatible: brak flag lub sama chłodnia.
            var incompatibleNone = Plan(Feature.None, null, -1L, -10L, -20L, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Fit);
            Assert.AreEqual(Outcome.Blocked, incompatibleNone.Status);
            CollectionAssert.AreEqual(new[] { Feature.Pallets }, incompatibleNone.MissingFeatures);
            Assert.IsFalse(incompatibleNone.Best.HasValue);
            Assert.AreEqual(0, incompatibleNone.Variants.Count);

            var incompatibleRefrig = Plan(Feature.Refrigeration, null, -1L, -10L, -20L, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRefrig.Fit);
            Assert.AreEqual(Outcome.Blocked, incompatibleRefrig.Status);
            CollectionAssert.AreEqual(new[] { Feature.Pallets }, incompatibleRefrig.MissingFeatures);

            // Compatible dociera do walidacji (błędna klasa wysokości -> InvalidData).
            var compatibleInvalid = Plan(Pallets, null, 1L, 0L, 100L, null);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleInvalid.Fit);
            Assert.AreEqual(Outcome.InvalidData, compatibleInvalid.Status);
            Assert.AreEqual("invalid_height_class", compatibleInvalid.ErrorCode);
        }

        [Test]
        public void RejectsInvalidIdsRangesDuplicatesAndOverflows()
        {
            var valid = new[] { W("M1", 480L, 1080L, 10L, 1000L, 10L, 1000L, 10L, S(TargetClass, 5L)) };

            Assert.AreEqual("invalid_height_class", Plan(Pallets, "", 1L, 0L, 100L, valid).ErrorCode);
            Assert.AreEqual("invalid_height_class", Plan(Pallets, " H200", 1L, 0L, 100L, valid).ErrorCode);
            Assert.AreEqual("invalid_required_count", Plan(Pallets, TargetClass, 0L, 0L, 100L, valid).ErrorCode);
            Assert.AreEqual("invalid_required_count", Plan(Pallets, TargetClass, -3L, 0L, 100L, valid).ErrorCode);
            Assert.AreEqual("invalid_start_minute", Plan(Pallets, TargetClass, 1L, -1L, 100L, valid).ErrorCode);
            Assert.AreEqual("invalid_deadline_minute", Plan(Pallets, TargetClass, 1L, 100L, 99L, valid).ErrorCode);
            Assert.AreEqual("warehouses_null", Plan(Pallets, TargetClass, 1L, 0L, 100L, null).ErrorCode);

            Assert.AreEqual("warehouse_null", Plan(Pallets, TargetClass, 1L, 0L, 100L, new Warehouse[] { null }).ErrorCode);
            Assert.AreEqual("invalid_warehouse_id", Plan(Pallets, TargetClass, 1L, 0L, 100L,
                new[] { W("M1 ", 0L, 10L, 1L, 1L, 1L, 1L, 1L, S(TargetClass, 1L)) }).ErrorCode);
            Assert.AreEqual("duplicate_warehouse_id", Plan(Pallets, TargetClass, 1L, 0L, 100L,
                new[] { valid[0], W("M1", 480L, 1080L, 5L, 100L, 1L, 100L, 1L, S(TargetClass, 1L)) }).ErrorCode);
            Assert.AreEqual("invalid_opening_window", Plan(Pallets, TargetClass, 1L, 0L, 100L,
                new[] { W("M1", -1L, 10L, 1L, 1L, 1L, 1L, 1L, S(TargetClass, 1L)) }).ErrorCode);
            Assert.AreEqual("invalid_opening_window", Plan(Pallets, TargetClass, 1L, 0L, 100L,
                new[] { W("M1", 10L, 10L, 1L, 1L, 1L, 1L, 1L, S(TargetClass, 1L)) }).ErrorCode);
            Assert.AreEqual("invalid_issue_minutes", Plan(Pallets, TargetClass, 1L, 0L, 100L,
                new[] { W("M1", 0L, 10L, -1L, 1L, 1L, 1L, 1L, S(TargetClass, 1L)) }).ErrorCode);
            Assert.AreEqual("invalid_leg", Plan(Pallets, TargetClass, 1L, 0L, 100L,
                new[] { W("M1", 0L, 10L, 1L, -1L, 1L, 1L, 1L, S(TargetClass, 1L)) }).ErrorCode);
            Assert.AreEqual("invalid_leg", Plan(Pallets, TargetClass, 1L, 0L, 100L,
                new[] { W("M1", 0L, 10L, 1L, 1L, 1L, 1L, -1L, S(TargetClass, 1L)) }).ErrorCode);
            Assert.AreEqual("warehouse_stock_null", Plan(Pallets, TargetClass, 1L, 0L, 100L,
                new[] { new Warehouse("M1", 0L, 10L, 1L, L(1L, 1L), L(1L, 1L), null) }).ErrorCode);
            Assert.AreEqual("invalid_stock_height_class", Plan(Pallets, TargetClass, 1L, 0L, 100L,
                new[] { W("M1", 0L, 10L, 1L, 1L, 1L, 1L, 1L, S("  ", 1L)) }).ErrorCode);
            Assert.AreEqual("invalid_stock_count", Plan(Pallets, TargetClass, 1L, 0L, 100L,
                new[] { W("M1", 0L, 10L, 1L, 1L, 1L, 1L, 1L, S(TargetClass, -1L)) }).ErrorCode);
            Assert.AreEqual("duplicate_stock_class", Plan(Pallets, TargetClass, 1L, 0L, 100L,
                new[] { W("M1", 0L, 10L, 1L, 1L, 1L, 1L, 1L, S(TargetClass, 1L), S(TargetClass, 2L)) }).ErrorCode);

            // Przepełnienia arytmetyki — także dla magazynu bez wymaganego zapasu.
            var distOverflow = Plan(Pallets, TargetClass, 1L, 0L, 100L,
                new[] { W("M-OVF-D", 0L, 10L, 1L, long.MaxValue, 1L, 1L, 1L, S("H160-200", 1L)) });
            Assert.AreEqual(Outcome.InvalidData, distOverflow.Status);
            Assert.AreEqual("distance_overflow", distOverflow.ErrorCode);

            var timeOverflow = Plan(Pallets, TargetClass, 1L, long.MaxValue, long.MaxValue,
                new[] { W("M-OVF-T", 0L, long.MaxValue, 1L, 1L, 1L, 1L, 1L, S(TargetClass, 1L)) });
            Assert.AreEqual(Outcome.InvalidData, timeOverflow.Status);
            Assert.AreEqual("time_overflow", timeOverflow.ErrorCode);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInput()
        {
            var warehouses = new List<Warehouse>(TypicalWarehouses());
            var snapshotIds = new List<string>();
            foreach (var w in warehouses)
                snapshotIds.Add(w.Id + ":" + w.Stock.Count);

            var first = Plan(Pallets, TargetClass, 12L, 480L, 600L, warehouses);
            var second = Plan(Pallets, TargetClass, 12L, 480L, 600L, warehouses);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Best, second.Best);
            Assert.AreEqual(first.Variants.Count, second.Variants.Count);
            for (int i = 0; i < first.Variants.Count; i++)
                Assert.AreEqual(first.Variants[i], second.Variants[i]);

            var afterIds = new List<string>();
            foreach (var w in warehouses)
                afterIds.Add(w.Id + ":" + w.Stock.Count);
            CollectionAssert.AreEqual(snapshotIds, afterIds);
            Assert.AreEqual("M-D", warehouses[0].Id);
            Assert.AreEqual("M-A", warehouses[3].Id);
        }
    }
}
