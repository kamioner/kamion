using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MiniGolfRescue;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic warehouse offers and continuous simulation minutes.
    public sealed class B7810Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Warehouse Offer(string id, long cost = 100, long load = 5,
            long drive = 15, int stock = 1, string revision = "R") =>
            new Warehouse(id, revision, stock, load, drive, cost);

        [Test]
        public void CheapestEligibleArrivesExactlyAtDeadlineAcrossMidnight()
        {
            var offers = new[] {
                Offer("late", 1, load: 6), Offer("old", 2, revision: "r"),
                Offer("empty", 3, stock: 0), Offer("fast", 101, drive: 1), Offer("ok")
            };
            var result = Choose(Pallets | CargoFit.Feature.LooseBulk, "R", 1430, 1450, offers);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("ok", result.Trip.Value.WarehouseId);
            Assert.AreEqual(1450L, result.Trip.Value.ArrivalMinute);
            Assert.AreEqual(100L, result.Trip.Value.CostGrosze);
        }

        [Test]
        public void EarlierThenOrdinalAndRepeatableWithoutReordering()
        {
            var offers = new[] { Offer("a", drive: 1), Offer("A"), Offer("Z", drive: 1) };
            var copy = (Warehouse[])offers.Clone();
            var first = Choose(Pallets, "R", 0, 20, offers);
            Assert.AreEqual("Z", first.Trip.Value.WarehouseId);
            Assert.AreEqual(first, Choose(Pallets, "R", 0, 20, offers));
            for (int i = 0; i < offers.Length; i++)
                Assert.AreEqual(copy[i], offers[i]);
            System.Array.Reverse(offers);
            Assert.AreEqual(first, Choose(Pallets, "R", 0, 20, offers));
        }

        [Test]
        public void NoEligibleWarehouse()
        {
            foreach (var rows in new[] {
                new Warehouse[0], new[] { Offer("x", stock: 0) },
                new[] { Offer("x", revision: "V") }, new[] { Offer("x", drive: 16) }
            })
            {
                var result = Choose(Pallets, "R", 0, 20, rows);
                Assert.AreEqual(Outcome.Infeasible, result.Status);
                Assert.IsNull(result.Trip);
            }
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            void Check(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var result = Choose(declared, null, -1, -2, null);
                Assert.AreEqual(expected, result.Fit);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.Trip);
            }
            Check(null, CargoFit.Verdict.Unknown);
            Check((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Check(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Check(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void InvalidInputDiscardsEarlierCandidate()
        {
            void Invalid(string revision, long start, long end, Warehouse[] rows)
            {
                var result = Choose(Pallets, revision, start, end, rows);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Trip);
            }
            var valid = Offer("ok");
            Invalid("R", 0, 30, null);
            Invalid(" ", 0, 30, new[] { valid });
            Invalid("R", -1, 30, new[] { valid });
            Invalid("R", 2, 1, new[] { valid });
            foreach (var bad in new[] {
                default(Warehouse), Offer(" "), Offer(" x"), Offer("ok", stock: 0),
                Offer("x", revision: null), Offer("x", stock: -1), Offer("x", cost: -1),
                Offer("x", load: -1), Offer("x", drive: -1),
                Offer("x", load: long.MaxValue), Offer("x", drive: long.MaxValue)
            })
                Invalid("R", 1, 30, new[] { valid, bad });
        }

        [Test]
        public void MaxMinuteIsRepresentable()
        {
            var result = Choose(Pallets, "R", long.MaxValue - 20, long.MaxValue,
                new[] { Offer("x", long.MaxValue) });
            Assert.AreEqual(long.MaxValue, result.Trip.Value.ArrivalMinute);
            Assert.AreEqual(long.MaxValue, result.Trip.Value.CostGrosze);
        }
    }
}
