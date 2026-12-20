using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MarketRearUnload;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // B-10311 · MarketRearUnload — WORKING_VALUE: fikcyjny scenariusz jarmarku
    // bożonarodzeniowego na Podlasiu (stoiska S1..S4, dwa rzędy naczepy).
    public class B10311Tests
    {
        const Feature Pallets = Feature.Pallets;

        static Row Row(string id, params Pallet[] pallets)
            => new Row(id, pallets);

        static Pallet P(string id, string stallId) => new Pallet(id, stallId);

        // Typowy scenariusz: R1 = [P1(S3), P2(S1), P3(S2), P4(S1)],
        // R2 = [Q1(S2), Q2(S3)], kolejność stoisk [S1, S4, S2, S3] (S4 bez palet).
        static IReadOnlyList<Row> TypicalRows() => new[]
        {
            Row("R2", P("Q1", "S2"), P("Q2", "S3")),
            Row("R1", P("P1", "S3"), P("P2", "S1"), P("P3", "S2"), P("P4", "S1")),
        };

        static readonly string[] TypicalOrder = { "S1", "S4", "S2", "S3" };

        [Test]
        public void TypicalExactResultPerStopAndRow()
        {
            var result = Evaluate(Pallets, TypicalRows(), TypicalOrder);

            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(4, result.Stops.Count);

            // Postój 0 (S1): w R1 najgłębsza dostawa to P4; P1 i P3 trzeba wyjąć.
            StopPlan s1 = result.Stops[0];
            Assert.AreEqual(0, s1.StopIndex);
            Assert.AreEqual("S1", s1.StallId);
            CollectionAssert.AreEqual(new[] { "P1", "P3" }, s1.TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "P2", "P4" }, s1.DeliveredPalletIds);
            Assert.AreEqual(2L, s1.TemporaryRemovalCount);
            Assert.AreEqual(2L, s1.DeliveredCount);
            Assert.AreEqual(2, s1.Rows.Count);
            // Rzędy w wyniku po ID ordinal: R1 przed R2, mimo kolejności wejścia.
            Assert.AreEqual("R1", s1.Rows[0].RowId);
            CollectionAssert.AreEqual(new[] { "P1", "P3" }, s1.Rows[0].TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "P2", "P4" }, s1.Rows[0].DeliveredPalletIds);
            // Dostarczone usunięte, reszta odtworzona w oryginalnej kolejności od drzwi.
            CollectionAssert.AreEqual(new[] { "P1", "P3" }, s1.Rows[0].RemainingPalletIds);
            Assert.AreEqual("R2", s1.Rows[1].RowId);
            CollectionAssert.AreEqual(new string[0], s1.Rows[1].TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new string[0], s1.Rows[1].DeliveredPalletIds);
            CollectionAssert.AreEqual(new[] { "Q1", "Q2" }, s1.Rows[1].RemainingPalletIds);

            // Postój 1 (S4): stoisko bez palet — pusty plan, kolejność zdarzeń zachowana.
            StopPlan s4 = result.Stops[1];
            Assert.AreEqual(1, s4.StopIndex);
            Assert.AreEqual("S4", s4.StallId);
            Assert.AreEqual(0L, s4.TemporaryRemovalCount);
            Assert.AreEqual(0L, s4.DeliveredCount);
            CollectionAssert.AreEqual(new[] { "P1", "P3" }, s4.Rows[0].RemainingPalletIds);

            // Postój 2 (S2): P1 zasłania P3 w R1; Q1 jest przy drzwiach w R2.
            StopPlan s2 = result.Stops[2];
            Assert.AreEqual("S2", s2.StallId);
            CollectionAssert.AreEqual(new[] { "P1" }, s2.TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "P3", "Q1" }, s2.DeliveredPalletIds);
            CollectionAssert.AreEqual(new[] { "P1" }, s2.Rows[0].RemainingPalletIds);
            CollectionAssert.AreEqual(new[] { "Q2" }, s2.Rows[1].RemainingPalletIds);

            // Postój 3 (S3): ostatnie palety, bez wyjęć.
            StopPlan s3 = result.Stops[3];
            Assert.AreEqual("S3", s3.StallId);
            CollectionAssert.AreEqual(new string[0], s3.TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "P1", "Q2" }, s3.DeliveredPalletIds);

            // Rzędy końcowe puste, posortowane po ID ordinal.
            Assert.AreEqual(2, result.FinalRows.Count);
            Assert.AreEqual("R1", result.FinalRows[0].RowId);
            Assert.AreEqual("R2", result.FinalRows[1].RowId);
            CollectionAssert.AreEqual(new string[0], result.FinalRows[0].RemainingPalletIds);
            CollectionAssert.AreEqual(new string[0], result.FinalRows[1].RemainingPalletIds);

            Assert.AreEqual(3L, result.TotalTemporaryRemovals);
            Assert.AreEqual(2L, result.PeakTemporaryRemovals);
            Assert.AreEqual(6L, result.TotalDeliveredPallets);
        }

        [Test]
        public void BoundaryTwoDeliveriesOnOneStopShareTheSameBlockingPallet()
        {
            // Dwie dostawy (D1, D2) na jednym postoju S1 dzielą tę samą przeszkodę X.
            var rows = new[] { Row("R1", P("X", "S2"), P("D1", "S1"), P("D2", "S1")) };
            var result = Evaluate(Pallets, rows, new[] { "S1", "S2" });

            Assert.AreEqual(Status.Complete, result.State);
            StopPlan s1 = result.Stops[0];
            // X liczona raz na postój, mimo że zasłania obie dostawy.
            CollectionAssert.AreEqual(new[] { "X" }, s1.TemporarilyRemovedPalletIds);
            Assert.AreEqual(1L, s1.TemporaryRemovalCount);
            CollectionAssert.AreEqual(new[] { "D1", "D2" }, s1.DeliveredPalletIds);
            Assert.AreEqual(2L, s1.DeliveredCount);
            CollectionAssert.AreEqual(new[] { "X" }, s1.Rows[0].RemainingPalletIds);

            StopPlan s2 = result.Stops[1];
            CollectionAssert.AreEqual(new string[0], s2.TemporarilyRemovedPalletIds);
            CollectionAssert.AreEqual(new[] { "X" }, s2.DeliveredPalletIds);

            Assert.AreEqual(1L, result.TotalTemporaryRemovals);
            Assert.AreEqual(1L, result.PeakTemporaryRemovals);
            Assert.AreEqual(3L, result.TotalDeliveredPallets);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidationWithoutResult()
        {
            // Unknown: deklaracja null.
            var unknownNull = Evaluate(null, null, null);
            Assert.AreEqual(Status.Unknown, unknownNull.State);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.IsFalse(unknownNull.HasPlan);
            Assert.AreEqual(0, unknownNull.Stops.Count);

            // Unknown: nieznany bit flagi.
            var unknownBit = Evaluate((Feature)8, null, null);
            Assert.AreEqual(Status.Unknown, unknownBit.State);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBit.Verdict);
            Assert.IsFalse(unknownBit.HasPlan);

            // Incompatible: brak zadeklarowanych cech / tylko chłodnia.
            var none = Evaluate(Feature.None, null, null);
            Assert.AreEqual(Status.Incompatible, none.State);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.Verdict);
            CollectionAssert.AreEqual(new[] { Feature.Pallets }, none.MissingFeatures);
            Assert.IsFalse(none.HasPlan);

            var refrigeration = Evaluate(Feature.Refrigeration, null, null);
            Assert.AreEqual(Status.Incompatible, refrigeration.State);
            CollectionAssert.AreEqual(new[] { Feature.Pallets }, refrigeration.MissingFeatures);

            // Compatible dociera do walidacji: te same nulle dają InvalidData, nie werdykt.
            var compatible = Evaluate(Pallets, null, null);
            Assert.AreEqual(Status.InvalidData, compatible.State);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Verdict);
            Assert.AreEqual("rows_null", compatible.ErrorCode);
        }

        [Test]
        public void RejectsInvalidIdsDuplicatesAndNullReferences()
        {
            var okRow = Row("R1", P("P1", "S1"));

            Assert.AreEqual("stall_order_null",
                Evaluate(Pallets, new[] { okRow }, null).ErrorCode);
            Assert.AreEqual("invalid_stall_id",
                Evaluate(Pallets, new[] { okRow }, new[] { " S1" }).ErrorCode);
            Assert.AreEqual("invalid_stall_id",
                Evaluate(Pallets, new[] { okRow }, new string[] { null }).ErrorCode);
            Assert.AreEqual("duplicate_stall_id",
                Evaluate(Pallets, new[] { okRow }, new[] { "S1", "S1" }).ErrorCode);
            Assert.AreEqual("invalid_row_id",
                Evaluate(Pallets, new[] { Row("", P("P1", "S1")) }, new[] { "S1" }).ErrorCode);
            Assert.AreEqual("duplicate_row_id",
                Evaluate(Pallets, new[] { okRow, Row("R1", P("P2", "S1")) }, new[] { "S1" }).ErrorCode);
            Assert.AreEqual("row_pallets_null",
                Evaluate(Pallets, new[] { new Row("R1", null) }, new[] { "S1" }).ErrorCode);
            Assert.AreEqual("invalid_pallet_id",
                Evaluate(Pallets, new[] { Row("R1", P("  ", "S1")) }, new[] { "S1" }).ErrorCode);
            Assert.AreEqual("invalid_pallet_stall_id",
                Evaluate(Pallets, new[] { Row("R1", P("P1", "")) }, new[] { "S1" }).ErrorCode);
            Assert.AreEqual("duplicate_pallet_id",
                Evaluate(Pallets, new[] { okRow, Row("R2", P("P1", "S1")) }, new[] { "S1" }).ErrorCode);

            foreach (var bad in new[]
            {
                Evaluate(Pallets, null, new[] { "S1" }),
                Evaluate(Pallets, new[] { okRow }, null),
                Evaluate(Pallets, new[] { okRow }, new[] { "S1", "S1" }),
                Evaluate(Pallets, new[] { okRow, Row("R1", P("P2", "S1")) }, new[] { "S1" }),
                Evaluate(Pallets, new[] { Row("R1", P("P1", "S1")), Row("R2", P("P1", "S1")) }, new[] { "S1" }),
            })
            {
                Assert.AreEqual(Status.InvalidData, bad.State);
                Assert.IsFalse(bad.HasPlan);
            }
        }

        [Test]
        public void StallOutsideRouteIsInfeasibleNotInvalidData()
        {
            var rows = new[]
            {
                Row("R1", P("P1", "S1"), P("PX", "S9")),
                Row("R2", P("Q1", "S9")),
            };
            var result = Evaluate(Pallets, rows, new[] { "S1" });

            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.AreEqual("stall_not_in_route", result.ErrorCode);
            Assert.IsFalse(result.HasPlan);
            CollectionAssert.AreEqual(new[] { "S9" }, result.UnvisitedStallIds);
            CollectionAssert.AreEqual(new[] { "PX", "Q1" }, result.UndeliveredPalletIds);
            Assert.AreEqual(0, result.Stops.Count);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInput()
        {
            var rows = TypicalRows();
            var order = new List<string>(TypicalOrder);
            var inputSnapshot = new List<string>();
            foreach (var row in rows)
            {
                inputSnapshot.Add(row.Id);
                foreach (var pallet in row.PalletsFromDoor)
                    inputSnapshot.Add(pallet.Id + ":" + pallet.StallId);
            }

            var first = Evaluate(Pallets, rows, order);
            var second = Evaluate(Pallets, rows, order);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalTemporaryRemovals, second.TotalTemporaryRemovals);
            Assert.AreEqual(first.PeakTemporaryRemovals, second.PeakTemporaryRemovals);
            Assert.AreEqual(first.TotalDeliveredPallets, second.TotalDeliveredPallets);
            Assert.AreEqual(first.Stops.Count, second.Stops.Count);
            for (int i = 0; i < first.Stops.Count; i++)
            {
                Assert.AreEqual(first.Stops[i].StallId, second.Stops[i].StallId);
                CollectionAssert.AreEqual(
                    first.Stops[i].TemporarilyRemovedPalletIds,
                    second.Stops[i].TemporarilyRemovedPalletIds);
                CollectionAssert.AreEqual(
                    first.Stops[i].DeliveredPalletIds,
                    second.Stops[i].DeliveredPalletIds);
            }
            for (int i = 0; i < first.FinalRows.Count; i++)
                CollectionAssert.AreEqual(
                    first.FinalRows[i].RemainingPalletIds,
                    second.FinalRows[i].RemainingPalletIds);

            // Wejście niezmienione: kolejność rzędów i palet dokładnie jak na wejściu
            // (R2 pierwszy mimo sortowania wyniku po ID ordinal).
            var after = new List<string>();
            foreach (var row in rows)
            {
                after.Add(row.Id);
                foreach (var pallet in row.PalletsFromDoor)
                    after.Add(pallet.Id + ":" + pallet.StallId);
            }
            CollectionAssert.AreEqual(inputSnapshot, after);
            CollectionAssert.AreEqual(TypicalOrder, order);
            Assert.AreEqual("R2", rows[0].Id);
        }
    }
}
