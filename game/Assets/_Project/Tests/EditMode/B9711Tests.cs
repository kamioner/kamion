using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.TableTennisSpareTrip;

namespace Game.Tests.EditMode
{
    // B-9711: fictional scenario data, all values WORKING_VALUE.
    // Distances in mm, speed 1_000_000 mm/min (1 km per continuous simulation minute),
    // warehouse windows half-open [open, close).
    public sealed class B9711Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        const long Speed = 1_000_000;

        static Warehouse Wh(string id, long open, long close, long issue, params string[] classes) =>
            new Warehouse { Id = id, OpenMinute = open, CloseMinute = close, IssueMinutes = issue, BallClasses = classes };

        static Leg L(string from, string to, long mm) => new Leg(from, to, mm);

        static readonly Warehouse[] TypicalWarehouses =
        {
            Wh("M1", 0, 1440, 10, "TRENING"),            // nearest, no PRO stock
            Wh("M2", 600, 700, 15, "PRO"),
            Wh("M3", 0, 1440, 5, "PRO", "TRENING")
        };

        static readonly Leg[] TypicalLegs =
        {
            L("Baza", "M1", 10_000_000), L("M1", "Hala", 10_000_000),
            L("Baza", "M2", 20_000_000), L("M2", "Hala", 20_000_000),
            L("Baza", "M3", 40_000_000), L("M3", "Hala", 10_000_000),
            L("Baza", "Hala", 25_000_000)
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Plan(null, null, null, -1, -2, 0, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.IsNull(unknownNull.Status);
            Assert.IsNull(unknownNull.Selection);

            var unknownBits = Plan((CargoFit.Feature)8, "Baza", "Hala", 600, 720, Speed, "PRO",
                TypicalWarehouses, TypicalLegs);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.IsNull(unknownBits.Status);
            Assert.IsNull(unknownBits.Selection);

            var incompatible = Plan(CargoFit.Feature.None, null, null, -1, -2, 0, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsNull(incompatible.Status);
            Assert.IsNull(incompatible.Selection);

            var compatible = Plan(Pallets, "Baza", "Hala", 600, 720, Speed, "PRO",
                TypicalWarehouses, TypicalLegs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Selected, compatible.Status);
        }

        [Test]
        public void SettlesTypicalScenarioExactly()
        {
            var (fit, status, selection) = Plan(Pallets, "Baza", "Hala", 600, 720, Speed, "PRO",
                TypicalWarehouses, TypicalLegs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Selected, status);
            // M2: arrive 620, service 620 (open 600), depart 635, return 655 <= 720, total 40 km.
            // M3: total 50 km -> M2 wins on distance even though both return at 655.
            Assert.AreEqual(new Variant(
                "M2", 20_000_000, 20_000_000, 40_000_000,
                20.0, 20.0, 620.0, 620.0, 635.0, 655.0), selection.Value);
        }

        [Test]
        public void BoundaryNearestWarehouseLacksStockFartherMakesDeadline()
        {
            // Nearest warehouse has no stock of class A; the farther one returns exactly at the deadline.
            var warehouses = new[]
            {
                Wh("N", 0, 1440, 5, "B"),
                Wh("F", 0, 1440, 20, "A")
            };
            var legs = new[]
            {
                L("O", "N", 5_000_000), L("N", "T", 5_000_000),
                L("O", "F", 40_000_000), L("F", "T", 40_000_000)
            };
            var (fit, status, selection) = Plan(Pallets, "O", "T", 100, 200, Speed, "A", warehouses, legs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Selected, status);
            // F: arrive 140, service 140, depart 160, return 200 == deadline (touch allowed).
            Assert.AreEqual(new Variant(
                "F", 40_000_000, 40_000_000, 80_000_000,
                40.0, 40.0, 140.0, 140.0, 160.0, 200.0), selection.Value);
        }

        [Test]
        public void ShortestDistanceThenEarliestReturnThenOrdinalId()
        {
            // Distance beats an earlier return: K is 20 km total returning at 120,
            // A2 is 60 km total returning at 60 -> K wins.
            var distanceFirst = Plan(Pallets, "O", "T", 0, 1000, Speed, "A",
                new[] { Wh("K", 0, 1440, 100, "A"), Wh("A2", 0, 1440, 0, "A") },
                new[] { L("O", "K", 10_000_000), L("K", "T", 10_000_000), L("O", "A2", 50_000_000), L("A2", "T", 10_000_000) });
            Assert.AreEqual(Outcome.Selected, distanceFirst.Status);
            Assert.AreEqual("K", distanceFirst.Selection.Value.WarehouseId);
            Assert.AreEqual(120.0, distanceFirst.Selection.Value.ReturnMinute);

            // Equal total distance: earliest return wins (Y and A2 return at 60, Z at 140).
            var tie = new[]
            {
                Wh("Z", 100, 1440, 10, "A"),
                Wh("Y", 0, 1440, 0, "A"),
                Wh("A2", 0, 1440, 0, "A")
            };
            var tieLegs = new[]
            {
                L("O", "Z", 30_000_000), L("Z", "T", 30_000_000),
                L("O", "Y", 40_000_000), L("Y", "T", 20_000_000),
                L("O", "A2", 50_000_000), L("A2", "T", 10_000_000)
            };
            var earliest = Plan(Pallets, "O", "T", 0, 1000, Speed, "A", tie, tieLegs);
            Assert.AreEqual(Outcome.Selected, earliest.Status);
            Assert.AreEqual(60_000_000, earliest.Selection.Value.TotalMm);
            Assert.AreEqual(60.0, earliest.Selection.Value.ReturnMinute);
            // Y and A2 tie on distance and return -> ordinal ID decides.
            Assert.AreEqual("A2", earliest.Selection.Value.WarehouseId);
        }

        [Test]
        public void DistinguishesNoStockFromLate()
        {
            // No warehouse stocks class X -> NoStock, not Late.
            var noStock = Plan(Pallets, "Baza", "Hala", 600, 720, Speed, "X",
                TypicalWarehouses, TypicalLegs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, noStock.Fit);
            Assert.AreEqual(Outcome.NoStock, noStock.Status);
            Assert.IsNull(noStock.Selection);

            // Stock exists but the only return is past the deadline -> Late.
            var late = Plan(Pallets, "O", "T", 0, 50, Speed, "A",
                new[] { Wh("W", 0, 1440, 5, "A") },
                new[] { L("O", "W", 40_000_000), L("W", "T", 40_000_000) });
            Assert.AreEqual(Outcome.Late, late.Status);
            Assert.IsNull(late.Selection);

            // Window already closed on arrival (arrive 40 >= close 30) -> Late, stock existed.
            var closed = Plan(Pallets, "O", "T", 0, 1000, Speed, "A",
                new[] { Wh("W", 0, 30, 5, "A") },
                new[] { L("O", "W", 40_000_000), L("W", "T", 10_000_000) });
            Assert.AreEqual(Outcome.Late, closed.Status);
            Assert.IsNull(closed.Selection);

            // Return one minute past the deadline is Late; exactly at the deadline is Selected.
            var tight = Plan(Pallets, "O", "T", 0, 84, Speed, "A",
                new[] { Wh("W", 0, 1440, 5, "A") },
                new[] { L("O", "W", 40_000_000), L("W", "T", 40_000_000) });
            Assert.AreEqual(Outcome.Late, tight.Status);
            var atDeadline = Plan(Pallets, "O", "T", 0, 85, Speed, "A",
                new[] { Wh("W", 0, 1440, 5, "A") },
                new[] { L("O", "W", 40_000_000), L("W", "T", 40_000_000) });
            Assert.AreEqual(Outcome.Selected, atDeadline.Status);
            Assert.AreEqual(85.0, atDeadline.Selection.Value.ReturnMinute);
        }

        [Test]
        public void RejectsInvalidData()
        {
            Warehouse[] okWh = { Wh("W", 0, 1440, 5, "A") };
            Leg[] okLegs = { L("O", "W", 1_000_000), L("W", "T", 1_000_000) };

            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, null, "T", 0, 10, Speed, "A", okWh, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, " ", "T", 0, 10, Speed, "A", okWh, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, " O", "T", 0, 10, Speed, "A", okWh, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "O", 0, 10, Speed, "A", okWh, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, null, okWh, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", -1, 10, Speed, "A", okWh, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 10, 5, Speed, "A", okWh, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, 0, "A", okWh, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, -5, "A", okWh, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A", null, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A", okWh, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A", new Warehouse[] { null }, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                new[] { Wh(null, 0, 10, 1, "A") }, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                new[] { Wh("W", 0, 10, 1, "A"), Wh("W", 0, 10, 1, "A") }, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                new[] { Wh("O", 0, 10, 1, "A") }, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                new[] { Wh("W", -1, 10, 1, "A") }, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                new[] { Wh("W", 10, 10, 1, "A") }, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                new[] { Wh("W", 0, 10, -1, "A") }, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                new[] { Wh("W", 0, 10, 1, (string)null) }, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                new[] { new Warehouse { Id = "W", OpenMinute = 0, CloseMinute = 10, IssueMinutes = 1, BallClasses = null } }, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                new[] { Wh("W", 0, 10, 1, "A", "A") }, okLegs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                okWh, new[] { L("O", "X", 1_000_000), L("X", "T", 1_000_000) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                okWh, new[] { L("O", "W", -1), L("W", "T", 1_000_000) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                okWh, new[] { L("O", "O", 5), L("O", "W", 1_000_000), L("W", "T", 1_000_000) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                okWh, new[] { L("O", "W", 1_000_000), L("O", "W", 2_000_000), L("W", "T", 1_000_000) }).Status);
            // Missing leg for the only stocked warehouse is bad data, not a late return.
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "O", "T", 0, 10, Speed, "A",
                okWh, new[] { L("O", "W", 1_000_000) }).Status);
        }

        [Test]
        public void RepeatDoesNotMutateInputs()
        {
            var warehouses = new[]
            {
                Wh("M1", 0, 1440, 10, "TRENING"),
                Wh("M2", 600, 700, 15, "PRO")
            };
            var legs = new[]
            {
                L("Baza", "M1", 10_000_000), L("M1", "Hala", 10_000_000),
                L("Baza", "M2", 20_000_000), L("M2", "Hala", 20_000_000)
            };
            var first = Plan(Pallets, "Baza", "Hala", 600, 720, Speed, "PRO", warehouses, legs);
            var second = Plan(Pallets, "Baza", "Hala", 600, 720, Speed, "PRO", warehouses, legs);

            Assert.AreEqual(Outcome.Selected, first.Status);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Selection.Value.WarehouseId, second.Selection.Value.WarehouseId);
            Assert.AreEqual(first.Selection.Value.ReturnMinute, second.Selection.Value.ReturnMinute);
            Assert.AreEqual(first.Selection.Value.TotalMm, second.Selection.Value.TotalMm);

            Assert.AreEqual(2, warehouses.Length);
            Assert.AreEqual("M1", warehouses[0].Id);
            Assert.AreEqual(10, warehouses[0].IssueMinutes);
            Assert.AreEqual(1, warehouses[0].BallClasses.Count);
            Assert.AreEqual("TRENING", warehouses[0].BallClasses[0]);
            Assert.AreEqual(4, legs.Length);
            Assert.AreEqual(20_000_000, legs[2].Millimeters);
            Assert.AreEqual("M2", legs[2].To);
        }
    }
}
