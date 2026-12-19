using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VolleyballSpareBalls;

namespace Game.Tests.EditMode
{
    // B-9811: fictional Podlasie volleyball tournament spare-ball detours, all values
    // WORKING_VALUE. Times are continuous whole simulation minutes, distances in mm.
    public sealed class B9811Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Warehouse Wh(string id, long open, long issue, Leg to, Leg from, params Stock[] stock) =>
            new Warehouse { Id = id, OpenMinute = open, IssueMinutes = issue,
                ToWarehouse = to, FromWarehouse = from, Stock = stock };

        // Departure 600 (10:00), deadline 780 (13:00).
        static readonly Warehouse[] TypicalWarehouses =
        {
            // Nearer but opens at 660: arrive 620, wait 40, issue ends 670, return 685.
            Wh("M1", 660, 10, new Leg(5_000_000, 20), new Leg(4_000_000, 15),
                new Stock("MVA", 8)),
            // Farther, already open: arrive 625, issue ends 635, return 655.
            Wh("M2", 600, 10, new Leg(8_000_000, 25), new Leg(6_000_000, 20),
                new Stock("MVA", 5)),
            // Has the class but not enough pieces (2 < 5): skipped entirely.
            Wh("M3", 0, 5, new Leg(9_000_000, 30), new Leg(4_500_000, 18),
                new Stock("INNA", 9), new Stock("MVA", 2))
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Plan(null, "MVA", 5, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.IsNull(unknownNull.Status);
            Assert.IsNull(unknownNull.Selection);

            var unknownBits = Plan((CargoFit.Feature)8, "MVA", 5, 0, 1, TypicalWarehouses);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.IsNull(unknownBits.Status);
            Assert.IsNull(unknownBits.Selection);

            var incompatible = Plan(CargoFit.Feature.None, "MVA", 5, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsNull(incompatible.Status);
            Assert.IsNull(incompatible.Selection);

            var wrongFeature = Plan(CargoFit.Feature.Refrigeration, "MVA", 5, 0, 1, TypicalWarehouses);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, wrongFeature.Fit);
            Assert.IsNull(wrongFeature.Status);
            Assert.IsNull(wrongFeature.Selection);

            var compatible = Plan(Pallets, "MVA", 5, 600, 780, TypicalWarehouses);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Selected, compatible.Status);
            Assert.IsTrue(compatible.Selection.HasValue);
        }

        [Test]
        public void SettlesTypicalScenarioExactly()
        {
            var (fit, status, run) = Plan(Pallets, "MVA", 5, 600, 780, TypicalWarehouses);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Selected, status);
            // M1 and M2 are feasible; M3 lacks stock. Shortest distance wins: M1 9,000,000 mm < M2 14,000,000 mm.
            Assert.AreEqual(
                new Run("M1", 9_000_000, 620, 40, 670, 685),
                run.Value);
        }

        [Test]
        public void BoundaryNearWarehouseStillClosedFartherMakesIt()
        {
            // Deadline 700: M1 (nearer, 9,000,000 mm) opens at 680 -> return 705, too late;
            // M2 (farther, 14,000,000 mm) is open on arrival -> return 645.
            var warehouses = new[]
            {
                Wh("M1", 680, 10, new Leg(5_000_000, 20), new Leg(4_000_000, 15), new Stock("MVA", 8)),
                Wh("M2", 600, 10, new Leg(8_000_000, 25), new Leg(6_000_000, 10), new Stock("MVA", 5))
            };
            var result = Plan(Pallets, "MVA", 5, 600, 700, warehouses);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual(new Run("M2", 14_000_000, 625, 0, 635, 645), result.Selection.Value);

            // Return exactly at the deadline is on time (touch allowed).
            var atDeadline = Plan(Pallets, "MVA", 5, 600, 705, warehouses);
            Assert.AreEqual(Outcome.Selected, atDeadline.Status);
            Assert.AreEqual(new Run("M1", 9_000_000, 620, 60, 690, 705), atDeadline.Selection.Value);

            // One minute earlier deadline and the near warehouse is late again.
            var beforeDeadline = Plan(Pallets, "MVA", 5, 600, 704, warehouses);
            Assert.AreEqual(Outcome.Selected, beforeDeadline.Status);
            Assert.AreEqual(new Run("M2", 14_000_000, 625, 0, 635, 645), beforeDeadline.Selection.Value);

            // No warehouse can make it: stock exists, so Late, not NoStock.
            var late = Plan(Pallets, "MVA", 5, 600, 644, warehouses);
            Assert.AreEqual(Outcome.Late, late.Status);
            Assert.IsNull(late.Selection);
        }

        [Test]
        public void ShortestDistanceThenEarliestReturnThenOrdinalId()
        {
            // Equal distance, different returns: earliest return wins.
            var byReturn = new[]
            {
                Wh("A", 0, 10, new Leg(6_000_000, 20), new Leg(4_000_000, 40), new Stock("MVA", 5)),
                Wh("B", 0, 10, new Leg(6_000_000, 20), new Leg(4_000_000, 30), new Stock("MVA", 5))
            };
            var result = Plan(Pallets, "MVA", 5, 600, 780, byReturn);
            Assert.AreEqual(new Run("B", 10_000_000, 620, 0, 630, 660), result.Selection.Value);

            // Equal distance and equal return: ordinal ID wins.
            var byId = new[]
            {
                Wh("b", 0, 10, new Leg(6_000_000, 20), new Leg(4_000_000, 30), new Stock("MVA", 5)),
                Wh("A", 0, 10, new Leg(6_000_000, 20), new Leg(4_000_000, 30), new Stock("MVA", 5))
            };
            var result2 = Plan(Pallets, "MVA", 5, 600, 780, byId);
            Assert.AreEqual(new Run("A", 10_000_000, 620, 0, 630, 660), result2.Selection.Value);

            // Shorter distance beats an earlier return.
            var byDistance = new[]
            {
                Wh("A", 0, 10, new Leg(6_000_000, 20), new Leg(5_000_000, 20), new Stock("MVA", 5)),
                Wh("B", 0, 10, new Leg(5_000_000, 20), new Leg(4_000_000, 20), new Stock("MVA", 5))
            };
            var result3 = Plan(Pallets, "MVA", 5, 600, 780, byDistance);
            Assert.AreEqual(new Run("B", 9_000_000, 620, 0, 630, 650), result3.Selection.Value);
        }

        [Test]
        public void DistinguishesNoStockFromLate()
        {
            var noStock = new[]
            {
                Wh("M1", 0, 10, new Leg(1_000_000, 5), new Leg(1_000_000, 5), new Stock("INNA", 9)),
                Wh("M2", 0, 10, new Leg(1_000_000, 5), new Leg(1_000_000, 5), new Stock("MVA", 2))
            };
            var result = Plan(Pallets, "MVA", 5, 600, 780, noStock);
            Assert.AreEqual(Outcome.NoStock, result.Status);
            Assert.IsNull(result.Selection);

            // Empty warehouse list is valid data with no stock.
            Assert.AreEqual(Outcome.NoStock, Plan(Pallets, "MVA", 5, 600, 780, new Warehouse[0]).Status);

            // Stock is sufficient but the deadline is unreachable -> Late.
            var late = Plan(Pallets, "MVA", 5, 600, 610,
                new[] { Wh("M1", 0, 10, new Leg(1_000_000, 20), new Leg(1_000_000, 20), new Stock("MVA", 9)) });
            Assert.AreEqual(Outcome.Late, late.Status);
            Assert.IsNull(late.Selection);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var one = new[] { Wh("M1", 0, 10, new Leg(1_000_000, 5), new Leg(1_000_000, 5), new Stock("MVA", 9)) };
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, null, 5, 600, 780, one).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "", 5, 600, 780, one).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, " ", 5, 600, 780, one).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, " MVA", 5, 600, 780, one).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 0, 600, 780, one).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", -3, 600, 780, one).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, -1, 780, one).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, -1, one).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780, new Warehouse[] { null }).Status);

            Warehouse Bad(System.Action<Warehouse> mutate)
            {
                var w = Wh("M1", 0, 10, new Leg(1_000_000, 5), new Leg(1_000_000, 5), new Stock("MVA", 9));
                mutate(w);
                return w;
            }

            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.Id = null) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.Id = " ") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.Id = "M1 "), Wh("M1", 0, 10, new Leg(1, 1), new Leg(1, 1), new Stock("MVA", 1)) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Wh("M1", 0, 10, new Leg(1, 1), new Leg(1, 1), new Stock("MVA", 1)),
                         Wh("M1", 0, 10, new Leg(1, 1), new Leg(1, 1), new Stock("MVA", 1)) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.OpenMinute = -1) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.IssueMinutes = 0) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.IssueMinutes = -5) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.ToWarehouse = new Leg(-1, 5)) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.ToWarehouse = new Leg(5, -1)) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.FromWarehouse = new Leg(-1, 5)) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.FromWarehouse = new Leg(5, -1)) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.Stock = null) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.Stock = new Stock[] { null }) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.Stock = new[] { new Stock(null, 1) }) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.Stock = new[] { new Stock("MVA", -1) }) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 5, 600, 780,
                new[] { Bad(w => w.Stock = new[] { new Stock("MVA", 1), new Stock("MVA", 2) }) }).Status);

            // Overflow of the distance sum is a range error.
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "MVA", 1, 0, 10,
                new[] { Wh("M1", 0, 1, new Leg(long.MaxValue, 0), new Leg(1, 0), new Stock("MVA", 1)) }).Status);
        }

        [Test]
        public void IsRepeatableHandlesOverflowAndLeavesInputsUnchanged()
        {
            var warehouses = new[]
            {
                Wh("M2", 0, 10, new Leg(8_000_000, 25), new Leg(6_000_000, 20), new Stock("MVA", 5)),
                Wh("M1", 660, 10, new Leg(5_000_000, 20), new Leg(4_000_000, 15), new Stock("MVA", 8))
            };
            var copy = (Warehouse[])warehouses.Clone();

            var first = Plan(Pallets, "MVA", 5, 600, 780, warehouses);
            var second = Plan(Pallets, "MVA", 5, 600, 780, warehouses);
            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Selection, second.Selection);
            Assert.AreEqual(new Run("M1", 9_000_000, 620, 40, 670, 685), first.Selection.Value);

            // Reversed input order gives the same selection.
            var reversed = (Warehouse[])warehouses.Clone();
            Array.Reverse(reversed);
            Assert.AreEqual(first.Selection, Plan(Pallets, "MVA", 5, 600, 780, reversed).Selection);

            CollectionAssert.AreEqual(copy, warehouses);
            Assert.AreEqual("M2", warehouses[0].Id);
            Assert.AreEqual(660, warehouses[1].OpenMinute);

            // Time-chain overflow: departure near long.MaxValue cannot overflow into a
            // feasible return; with stock present the outcome is Late, not a crash.
            const long end = long.MaxValue;
            var edge = new[] { Wh("M1", 0, 10, new Leg(100, 10), new Leg(100, 10), new Stock("MVA", 9)) };
            Assert.AreEqual(Outcome.Late, Plan(Pallets, "MVA", 5, end - 5, end, edge).Status);

            // Return exactly at long.MaxValue deadline is on time and does not overflow.
            var atEdge = new[]
            {
                Wh("M1", 0, 10, new Leg(100, 5), new Leg(100, end - 15), new Stock("MVA", 9))
            };
            var edgeResult = Plan(Pallets, "MVA", 5, 0, end, atEdge);
            Assert.AreEqual(Outcome.Selected, edgeResult.Status);
            Assert.AreEqual(new Run("M1", 200, 5, 0, 15, end), edgeResult.Selection.Value);
        }
    }
}
