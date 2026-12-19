using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ArcheryQuiverPeak;

namespace Game.Tests.EditMode
{
    // Fictional scenario, WORKING_VALUE.
    public class B10206Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PeakAndShortageAreIndependentPerSize()
        {
            var stock = new[] { new Stock("s", 9), new Stock("S", 4), new Stock("Z", 0) };
            var bookings = new[]
            {
                new Reservation("b", "S", 1440, 1450, 3),
                new Reservation("a", "S", 1430, 1445, 5),
                new Reservation("c", "s", 1435, 1460, 2),
                new Reservation("d", "S", 1451, 1460, 6)
            };
            var original = (Reservation[])bookings.Clone();
            var inventory = (Stock[])stock.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Calculate(Pallets, stock, bookings);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.AreEqual(Outcome.DeliveryRequired, result.Status);
                Assert.AreEqual(3, result.Sizes.Count);
                CheckSize(result.Sizes[0], "S", 8, 4);
                CheckSize(result.Sizes[1], "Z", 0, 0);
                CheckSize(result.Sizes[2], "s", 2, 0);
                CollectionAssert.AreEqual(original, bookings);
                CollectionAssert.AreEqual(inventory, stock);
            }
        }

        private static void CheckSize(Demand actual, string id, long peak, long delivery)
        {
            Assert.AreEqual(id, actual.SizeId);
            Assert.AreEqual(peak, actual.Peak);
            Assert.AreEqual(delivery, actual.ToDeliver);
        }

        [Test]
        public void ReturnAtIssueMinuteFreesAllStock()
        {
            var result = Calculate(Pallets, new[] { new Stock("M", long.MaxValue) }, new[]
            {
                new Reservation("a", "M", 10, long.MaxValue, long.MaxValue),
                new Reservation("z", "M", 0, 10, long.MaxValue)
            });
            Assert.AreEqual(Outcome.Ready, result.Status);
            CheckSize(result.Sizes[0], "M", long.MaxValue, 0);
        }

        [Test]
        public void FitGatePrecedesInputValidation()
        {
            var unknown = Calculate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsNull(unknown.Sizes);
            var rejected = Calculate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Fit);
            Assert.AreEqual(Outcome.Blocked, rejected.Status);
            Assert.IsNull(rejected.Sizes);
        }

        [Test]
        public void RejectsInvalidDataWithoutPartialResults()
        {
            var stock = new[] { new Stock("M", 1) };
            var valid = new Reservation("x", "M", 0, 5, 1);
            Invalid(null, valid);
            Invalid(stock, null);
            Invalid(new[] { new Stock("M", -1) }, valid);
            Invalid(new[] { new Stock(" ", 0) });
            Invalid(new[] { stock[0], stock[0] });
            Invalid(stock, valid, valid);
            Invalid(stock, new Reservation(" ", "M", 0, 1, 1));
            Invalid(stock, new Reservation("x", "m", 0, 1, 1));
            Invalid(stock, new Reservation("x", null, 0, 1, 1));
            Invalid(stock, new Reservation("x", "M", -1, 1, 1));
            Invalid(stock, new Reservation("x", "M", 1, 1, 1));
            Invalid(stock, new Reservation("x", "M", 2, 1, 1));
            Invalid(stock, new Reservation("x", "M", 0, 1, 0));
            Invalid(stock, valid, new Reservation("y", "M", 4, 6, long.MaxValue));
        }

        private static void Invalid(Stock[] stock, params Reservation[] bookings)
        {
            var result = Calculate(Pallets, stock, bookings);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Sizes);
        }
    }
}
