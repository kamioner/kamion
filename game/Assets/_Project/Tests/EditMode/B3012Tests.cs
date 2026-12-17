using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BikeRescueStop;
using Counts = System.Collections.Generic.Dictionary<string, int>;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All fixtures are WORKING_VALUE.
    public class B3012Tests
    {
        private static Stop Point(string id, int extra, int city, int child = 0, long arrival = 99)
        {
            return new Stop { Id = id, DetourMinutes = extra, ArrivalMinute = arrival,
                ClosingMinute = 100, Shortages = new Counts { ["city"] = city, ["child"] = child } };
        }

        [Test]
        public void CoversOnlyAvailableTypesBeforeClosingWithinBudget()
        {
            var stock = new Counts { ["city"] = 3, ["child"] = 2 };
            var missing = Point("missing", 0, 1);
            missing.Shortages = new Counts { ["cargo"] = 1000, ["city"] = 1 };
            var result = Choose(Feature.Pallets, 5, stock, new[] {
                missing, Point("closed", 0, 3, 2, 100), Point("far", 6, 3, 2),
                Point("near", 1, 3), Point("winner", 5, 8, 1) });
            Assert.AreEqual(Status.Selected, result.State);
            Assert.AreEqual("winner", result.StopId);
            Assert.AreEqual(4L, result.Total);
            Assert.AreEqual(2, result.Delivery.Count);
            Assert.AreEqual(3, result.Delivery["city"]);
            Assert.AreEqual(1, result.Delivery["child"]);
        }

        [Test]
        public void BreaksTiesByDetourThenOrdinalId()
        {
            var result = Choose(Feature.Pallets, 5, new Counts { ["city"] = 1 },
                new[] { Point("A", 5, 1), Point("a", 2, 1), Point("Z", 2, 1) });
            Assert.AreEqual("Z", result.StopId);
        }

        [Test]
        public void GatesBeforeValidation()
        {
            Assert.AreEqual(Status.Unknown, Choose(null, -1, null, null).State);
            Assert.AreEqual(Status.Incompatible, Choose(Feature.None, -1, null, null).State);
            Assert.AreEqual(Status.InvalidInput, Choose(Feature.Pallets, -1, null, null).State);
        }

        [Test]
        public void DistinguishesInvalidDataFromZeroCoverage()
        {
            var stock = new Counts { ["city"] = 1 };
            var valid = Point("A", 0, 1);
            Assert.AreEqual(Status.InvalidInput, Choose(Feature.Pallets, 0, stock,
                new[] { valid, Point("B", 1, -1) }).State);
            Assert.AreEqual(Status.InvalidInput, Choose(Feature.Pallets, 0, stock,
                new[] { Point(" ", 0, 1) }).State);
            Assert.AreEqual(Status.InvalidInput, Choose(Feature.Pallets, 0, stock,
                new[] { valid, valid }).State);
            var zero = Choose(Feature.Pallets, 0, stock, new[] { Point("B", 0, 0, 99) });
            Assert.AreEqual(Status.NoSolution, zero.State);
            Assert.AreEqual(0, zero.Delivery.Count);
        }

        [Test]
        public void TotalsBeyondIntRange()
        {
            var result = Choose(Feature.Pallets, 0,
                new Counts { ["city"] = int.MaxValue, ["child"] = int.MaxValue },
                new[] { Point("A", 0, int.MaxValue, int.MaxValue) });
            Assert.AreEqual(2L * int.MaxValue, result.Total);
        }
    }
}
