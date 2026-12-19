using System;
using Game.Gameplay;
using NUnit.Framework;
using T = Game.Gameplay.TableTennisTableDeadline;
using Pallet = Game.Gameplay.TableTennisTableDeadline.Pallet;
using Arr = Game.Gameplay.TableTennisTableDeadline.Arrival;
using Table = Game.Gameplay.TableTennisTableDeadline.Table;

namespace Game.Tests.EditMode
{
    // B-9708: fictional tournament scenario data, all times WORKING_VALUE
    // (ciągłe minuty symulacji, przedziały [od, do)).
    public sealed class B9708Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static readonly Pallet[] FourPallets =
        {
            new Pallet("P-1"), new Pallet("P-2"), new Pallet("P-3"), new Pallet("P-4")
        };

        private static readonly Arr[] TypicalArrivals =
        {
            new Arr("P-1", 40), new Arr("P-2", 80), new Arr("P-3", 50)
        };

        private static readonly Table[] TypicalTables =
        {
            new Table("T-1", 100, 10, new[] { "P-1", "P-2" }),
            new Table("T-2", 120, 5, new[] { "P-2", "P-3" }),
            new Table("T-3", 200, 20, new[] { "P-1" })
        };

        [Test]
        public void ComputesTypicalScenarioExactly()
        {
            var (fit, status, result) = T.Evaluate(Pallets, FourPallets, TypicalArrivals, TypicalTables);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(T.Outcome.Ready, status);
            Assert.IsNotNull(result);
            Assert.AreEqual(3, result.Rows.Count);
            Assert.AreEqual(3, result.ReadyCount);
            Assert.AreEqual(0, result.LateCount);

            // Rows keep the input table order; the shared pallet P-2 (latest arrival 80)
            // drives readiness of both tables that use it.
            Assert.AreEqual("T-1", result.Rows[0].TableId);
            Assert.AreEqual(100L, result.Rows[0].MatchStartMinute);
            Assert.AreEqual(90L, result.Rows[0].ReadyMinute);
            Assert.AreEqual(10L, result.Rows[0].SlackMinutes);
            Assert.IsTrue(result.Rows[0].IsReady);
            Assert.AreEqual(0, result.Rows[0].MissingPalletIds.Count);

            Assert.AreEqual("T-2", result.Rows[1].TableId);
            Assert.AreEqual(85L, result.Rows[1].ReadyMinute);
            Assert.AreEqual(35L, result.Rows[1].SlackMinutes);
            Assert.IsTrue(result.Rows[1].IsReady);

            Assert.AreEqual("T-3", result.Rows[2].TableId);
            Assert.AreEqual(60L, result.Rows[2].ReadyMinute);
            Assert.AreEqual(140L, result.Rows[2].SlackMinutes);
            Assert.IsTrue(result.Rows[2].IsReady);
        }

        [Test]
        public void OneLateSharedPalletHitsAllTablesUsingIt()
        {
            var arrivals = new[] { new Arr("P-1", 40), new Arr("P-2", 150), new Arr("P-3", 50) };
            var (fit, status, result) = T.Evaluate(Pallets, FourPallets, arrivals, TypicalTables);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(T.Outcome.Infeasible, status);
            Assert.AreEqual(1, result.ReadyCount);
            Assert.AreEqual(2, result.LateCount);

            Assert.AreEqual("T-1", result.Rows[0].TableId);
            Assert.IsFalse(result.Rows[0].IsReady);
            Assert.AreEqual(160L, result.Rows[0].ReadyMinute);
            Assert.AreEqual(-60L, result.Rows[0].SlackMinutes);
            Assert.AreEqual(1, result.Rows[0].MissingPalletIds.Count);
            Assert.AreEqual("P-2", result.Rows[0].MissingPalletIds[0]);

            Assert.AreEqual("T-2", result.Rows[1].TableId);
            Assert.IsFalse(result.Rows[1].IsReady);
            Assert.AreEqual(155L, result.Rows[1].ReadyMinute);
            Assert.AreEqual(-35L, result.Rows[1].SlackMinutes);
            Assert.AreEqual("P-2", result.Rows[1].MissingPalletIds[0]);

            Assert.AreEqual("T-3", result.Rows[2].TableId);
            Assert.IsTrue(result.Rows[2].IsReady);
            Assert.AreEqual(140L, result.Rows[2].SlackMinutes);
            Assert.AreEqual(0, result.Rows[2].MissingPalletIds.Count);
        }

        [Test]
        public void BoundaryAssemblyEndsExactlyAtMatchStart()
        {
            var tables = new[] { new Table("T-1", 100, 20, new[] { "P-1" }) };
            var arrivals = new[] { new Arr("P-1", 80) };
            var (fit, status, result) = T.Evaluate(Pallets, FourPallets, arrivals, tables);
            Assert.AreEqual(T.Outcome.Ready, status);
            Assert.AreEqual(100L, result.Rows[0].ReadyMinute);
            Assert.AreEqual(0L, result.Rows[0].SlackMinutes);
            Assert.IsTrue(result.Rows[0].IsReady);
            Assert.AreEqual(0, result.Rows[0].MissingPalletIds.Count);
        }

        [Test]
        public void MissingPalletAndLatestArrivalTieBreakByOrdinalId()
        {
            var pallets = new[] { new Pallet("P-A"), new Pallet("P-B"), new Pallet("P-C") };
            var arrivals = new[] { new Arr("P-A", 30), new Arr("P-B", 30) };
            var tables = new[] { new Table("T-1", 30, 5, new[] { "P-C", "P-A", "P-B" }) };
            var (fit, status, result) = T.Evaluate(Pallets, pallets, arrivals, tables);
            Assert.AreEqual(T.Outcome.Infeasible, status);
            Assert.AreEqual(1, result.LateCount);

            var row = result.Rows[0];
            Assert.IsFalse(row.IsReady);
            Assert.AreEqual(35L, row.ReadyMinute);
            Assert.AreEqual(-5L, row.SlackMinutes);
            // P-C never arrived; P-A and P-B tie at the latest arrival (30); ordinal order.
            Assert.AreEqual(3, row.MissingPalletIds.Count);
            Assert.AreEqual("P-A", row.MissingPalletIds[0]);
            Assert.AreEqual("P-B", row.MissingPalletIds[1]);
            Assert.AreEqual("P-C", row.MissingPalletIds[2]);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var arrivals = new[] { new Arr("P-1", 10) };
            var tables = new[] { new Table("T-1", 100, 5, new[] { "P-1" }) };

            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, null, arrivals, tables).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, FourPallets, null, tables).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, FourPallets, arrivals, null).Status);
            Assert.IsNull(T.Evaluate(Pallets, null, arrivals, tables).Result);

            // Pallet IDs: blank, untrimmed, duplicate.
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets,
                new[] { new Pallet(" ") }, arrivals, tables).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets,
                new[] { new Pallet(" P-1") }, arrivals, tables).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets,
                new[] { new Pallet("P-1"), new Pallet("P-1") }, arrivals, tables).Status);

            // Arrivals: unknown pallet, blank ID, negative minute.
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, FourPallets,
                new[] { new Arr("X-9", 10) }, tables).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, FourPallets,
                new[] { new Arr(" ", 10) }, tables).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, FourPallets,
                new[] { new Arr("P-1", -1) }, tables).Status);

            // Tables: blank/duplicate ID, negative match start, negative assembly,
            // null/empty requirements, unknown pallet reference, duplicate requirement.
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, FourPallets, arrivals,
                new[] { new Table(" ", 100, 5, new[] { "P-1" }) }).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, FourPallets, arrivals,
                new[] { new Table("T-1", 100, 5, new[] { "P-1" }), new Table("T-1", 90, 5, new[] { "P-1" }) }).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, FourPallets, arrivals,
                new[] { new Table("T-1", -1, 5, new[] { "P-1" }) }).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, FourPallets, arrivals,
                new[] { new Table("T-1", 100, -5, new[] { "P-1" }) }).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, FourPallets, arrivals,
                new[] { new Table("T-1", 100, 5, null) }).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, FourPallets, arrivals,
                new[] { new Table("T-1", 100, 5, new string[0]) }).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, FourPallets, arrivals,
                new[] { new Table("T-1", 100, 5, new[] { "X-9" }) }).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Evaluate(Pallets, FourPallets, arrivals,
                new[] { new Table("T-1", 100, 5, new[] { "P-1", "P-1" }) }).Status);
        }

        [Test]
        public void OverflowOfReadinessIsInvalidData()
        {
            var arrivals = new[] { new Arr("P-1", long.MaxValue) };
            var tables = new[] { new Table("T-1", 100, 1, new[] { "P-1" }) };
            var over = T.Evaluate(Pallets, FourPallets, arrivals, tables);
            Assert.AreEqual(CargoFit.Verdict.Compatible, over.Fit);
            Assert.AreEqual(T.Outcome.InvalidData, over.Status);
            Assert.IsNull(over.Result);

            // No overflow when assembly is zero: ready = long.MaxValue, slack very negative.
            var tablesZero = new[] { new Table("T-1", 100, 0, new[] { "P-1" }) };
            var late = T.Evaluate(Pallets, FourPallets, arrivals, tablesZero);
            Assert.AreEqual(T.Outcome.Infeasible, late.Status);
            Assert.AreEqual(long.MaxValue, late.Result.Rows[0].ReadyMinute);
            Assert.AreEqual(100L - long.MaxValue, late.Result.Rows[0].SlackMinutes);
        }

        [Test]
        public void GatePrecedesValidationAndCoversThreeVerdicts()
        {
            // Unknown: null declaration and unknown feature bits, even with invalid data.
            var unknown = T.Evaluate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(T.Outcome.FitBlocked, unknown.Status);
            Assert.IsNull(unknown.Result);

            var unknownBits = T.Evaluate((CargoFit.Feature)8, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.AreEqual(T.Outcome.FitBlocked, unknownBits.Status);
            Assert.IsNull(unknownBits.Result);

            var incompatible = T.Evaluate(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(T.Outcome.FitBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Result);

            var compatible = T.Evaluate(Pallets, FourPallets, TypicalArrivals, TypicalTables);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(T.Outcome.Ready, compatible.Status);
            Assert.IsNotNull(compatible.Result);

            var superset = T.Evaluate(Pallets | CargoFit.Feature.Refrigeration,
                FourPallets, TypicalArrivals, TypicalTables);
            Assert.AreEqual(CargoFit.Verdict.Compatible, superset.Fit);
            Assert.AreEqual(T.Outcome.Ready, superset.Status);
        }

        [Test]
        public void EventOrderMattersAndEvaluationIsRepeatable()
        {
            var pallets = new[] { new Pallet("P-1") };
            var tables = new[] { new Table("T-1", 100, 0, new[] { "P-1" }) };

            // Stream order is preserved: the later event for the same pallet wins.
            var first = T.Evaluate(Pallets, pallets, new[] { new Arr("P-1", 10), new Arr("P-1", 30) }, tables);
            Assert.AreEqual(30L, first.Result.Rows[0].ReadyMinute);
            Assert.AreEqual(70L, first.Result.Rows[0].SlackMinutes);

            var reversed = T.Evaluate(Pallets, pallets, new[] { new Arr("P-1", 30), new Arr("P-1", 10) }, tables);
            Assert.AreEqual(10L, reversed.Result.Rows[0].ReadyMinute);
            Assert.AreEqual(90L, reversed.Result.Rows[0].SlackMinutes);

            // Repeat call on unchanged inputs gives the same full result and does not mutate them.
            var palletsClone = (Pallet[])FourPallets.Clone();
            var arrivalsClone = (Arr[])TypicalArrivals.Clone();
            var tablesClone = (Table[])TypicalTables.Clone();
            var a = T.Evaluate(Pallets, FourPallets, TypicalArrivals, TypicalTables);
            var b = T.Evaluate(Pallets, FourPallets, TypicalArrivals, TypicalTables);
            Assert.AreEqual(a.Fit, b.Fit);
            Assert.AreEqual(a.Status, b.Status);
            Assert.AreEqual(a.Result.Rows.Count, b.Result.Rows.Count);
            for (int i = 0; i < a.Result.Rows.Count; i++)
            {
                Assert.AreEqual(a.Result.Rows[i].TableId, b.Result.Rows[i].TableId);
                Assert.AreEqual(a.Result.Rows[i].ReadyMinute, b.Result.Rows[i].ReadyMinute);
                Assert.AreEqual(a.Result.Rows[i].SlackMinutes, b.Result.Rows[i].SlackMinutes);
                Assert.AreEqual(a.Result.Rows[i].IsReady, b.Result.Rows[i].IsReady);
                Assert.AreEqual(a.Result.Rows[i].MissingPalletIds.Count, b.Result.Rows[i].MissingPalletIds.Count);
            }
            for (int i = 0; i < FourPallets.Length; i++)
                Assert.AreEqual(palletsClone[i].Id, FourPallets[i].Id);
            for (int i = 0; i < TypicalArrivals.Length; i++)
            {
                Assert.AreEqual(arrivalsClone[i].PalletId, TypicalArrivals[i].PalletId);
                Assert.AreEqual(arrivalsClone[i].Minute, TypicalArrivals[i].Minute);
            }
            for (int i = 0; i < TypicalTables.Length; i++)
            {
                Assert.AreEqual(tablesClone[i].Id, TypicalTables[i].Id);
                Assert.AreEqual(tablesClone[i].MatchStartMinute, TypicalTables[i].MatchStartMinute);
                Assert.AreEqual(tablesClone[i].AssemblyMinutes, TypicalTables[i].AssemblyMinutes);
                Assert.AreEqual(tablesClone[i].RequiredPalletIds.Count, TypicalTables[i].RequiredPalletIds.Count);
            }
        }
    }
}
