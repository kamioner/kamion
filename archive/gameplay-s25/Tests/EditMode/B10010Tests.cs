using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CurlingDockWindow;

namespace Game.Tests.EditMode
{
    public class B10010Tests
    {
        // WORKING_VALUE — fictional tournament, continuous minutes across midnight.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void EarliestArrivalWinsOrdinalTieWithoutReordering()
        {
            var trips = new[] { new Trip("B", 1460), new Trip("a", 1450),
                new Trip("X", 1439), new Trip("Z", 1450) };
            var original = (Trip[])trips.Clone();
            var result = Select(Pallets, trips, 1440, 1510, 10, 35);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("Z", result.Selection.Value.Trip.Id);
            Assert.AreEqual(1450L, result.Selection.Value.Trip.ArrivalMinute);
            Assert.AreEqual(15L, result.Selection.Value.SpareMinutes);
            Assert.AreEqual(result, Select(Pallets, trips, 1440, 1510, 10, 35));
            CollectionAssert.AreEqual(original, trips);
        }

        [Test]
        public void ReleaseAndMatchBoundariesAreAllowed()
        {
            var result = Select(Pallets, new[] { new Trip("A", 60) }, 60, 105, 10, 35);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual(0L, result.Selection.Value.SpareMinutes);
        }

        [Test]
        public void LateOrUnavailableTripsHaveNoSelection()
        {
            foreach (var trips in new[] { new Trip[0], new[] { new Trip("A", 59) },
                         new[] { new Trip("B", 61) } })
            {
                var result = Select(Pallets, trips, 60, 105, 10, 35);
                Assert.AreEqual(Outcome.Infeasible, result.Status);
                Assert.IsNull(result.Selection);
            }
        }

        [Test]
        public void InvalidRowsAlsoRejectAnOtherwiseValidChoice()
        {
            foreach (var bad in new[] { default(Trip), new Trip(" ", 3), new Trip("A", 4),
                         new Trip("B", -1) })
            {
                var result = Select(Pallets, new[] { new Trip("A", 1), bad }, 0, 10, 1, 1);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Selection);
            }
        }

        [Test]
        public void RejectsMissingListAndInvalidTimes()
        {
            var trips = new Trip[0];
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, null, 0, 10, 1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, trips, -1, 10, 1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, trips, 0, -1, 1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, trips, 0, 10, 0, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, trips, 0, 10, 1, -1).Status);
        }

        [Test]
        public void CargoVerdictPrecedesScheduleValidation()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None })
            {
                var result = Select(declared, null, 0, 10, 1, 1);
                var expected = declared == CargoFit.Feature.None
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown;
                Assert.AreEqual(expected, result.Fit);
                Assert.AreEqual(Outcome.CargoBlocked, result.Status);
                Assert.IsNull(result.Selection);
            }
        }

        [Test]
        public void ExtremeDurationsCannotWrapIntoFeasibleWindow()
        {
            var trips = new[] { new Trip("A", long.MaxValue - 2) };
            Assert.AreEqual(0L, Select(Pallets, trips, 0, long.MaxValue, 1, 1).Selection.Value.SpareMinutes);
            Assert.AreEqual(Outcome.Infeasible, Select(Pallets, trips, 0, long.MaxValue,
                long.MaxValue, long.MaxValue).Status);
        }
    }
}
