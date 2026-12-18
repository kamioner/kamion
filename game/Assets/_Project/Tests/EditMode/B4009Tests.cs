using NUnit.Framework;
using static Game.Gameplay.NewsprintFeeder;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic schedule, package counts and transfer durations.
    public sealed class B4009Tests
    {
        private static Result Choose(params Departure[] trips) =>
            Plan(Feature.Pallets, "01", 4, 1438, 5, trips);

        [Test]
        public void EarliestFeasibleTripAcrossMidnightPreservesInput()
        {
            var trips = new[]
            {
                new Departure("late", "01", 1460, 9),
                new Departure("early", "01", 1442, 4),
                new Departure("other", "1", 1443, 5),
                new Departure("small", "01", 1444, 3),
                new Departure("chosen", "01", 1450, 4)
            };
            var original = (Departure[])trips.Clone();
            var result = Choose(trips);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual("chosen", result.Selected.Value.Id);
            Assert.AreEqual(7L, result.SpareMinutes);
            CollectionAssert.AreEqual(original, trips);
        }

        [Test]
        public void ExactFinishAndOrdinalTieInEitherOrder()
        {
            var a = new Departure("a", "01", 1443, 5);
            var z = new Departure("Z", "01", 1443, 4);
            Assert.AreEqual("Z", Choose(a, z).Selected.Value.Id);
            Assert.AreEqual("Z", Choose(z, a).Selected.Value.Id);
            Assert.AreEqual(0L, Choose(a, z).SpareMinutes);
        }

        [Test]
        public void CannotSplitBatchAcrossTrips()
        {
            var result = Choose(new Departure("a", "01", 1443, 3),
                new Departure("b", "01", 1444, 2), new Departure("c", "01", 1445, 0));
            Assert.AreEqual(Outcome.NoDeparture, result.Status);
            Assert.IsNull(result.Selected);
            Assert.IsNull(result.SpareMinutes);
            Assert.AreEqual(Outcome.NoDeparture, Choose().Status);
        }

        [Test]
        public void CargoVerdictPrecedesInvalidRequest()
        {
            Assert.AreEqual(Outcome.Unknown, Plan(null, null, 0, -1, -1, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Plan(Feature.None, null, 0, -1, -1, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Feature.Pallets, null, 0, -1, -1, null).Status);
        }

        [Test]
        public void ValidateWholeScheduleEvenAfterMatch()
        {
            var first = new Departure("a", "01", 1443, 4);
            Assert.AreEqual(Outcome.InvalidData, Choose(first, new Departure("a", "02", 1450, 1)).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(first, new Departure(" ", "01", 0, 0)).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(new Departure("b", "", 0, 0)).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(new Departure("b", "01", -1, 0)).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(new Departure("b", "01", 0, -1)).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(null).Status);
        }

        [Test]
        public void RejectInvalidBatchAndTimeOverflow()
        {
            var trips = new[] { new Departure("a", "01", long.MaxValue, int.MaxValue) };
            const Feature fit = Feature.Pallets;
            Assert.AreEqual(Outcome.InvalidData, Plan(fit, " ", 1, 0, 0, trips).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(fit, "01", 0, 0, 0, trips).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(fit, "01", 1, -1, 0, trips).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(fit, "01", 1, 0, -1, trips).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(fit, "01", 1, long.MaxValue, 1, trips).Status);
            Assert.AreEqual(long.MaxValue, Plan(fit, "01", int.MaxValue, 0, 0, trips).SpareMinutes);
        }
    }
}
