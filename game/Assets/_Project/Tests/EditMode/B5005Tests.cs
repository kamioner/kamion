using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RinkSkates;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic minutes, size IDs and pair counts.
    public class B5005Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        [Test]
        public void PeaksAndShortagesStaySeparateAndRepeatable()
        {
            var stock = new[] { new Stock("9", 10), new Stock("2", 0), new Stock("10", 2, 3) };
            var bookings = new[] {
                new Reservation("b", "10", 1440, 1450, 3),
                new Reservation("a", "10", 1430, 1439, 2),
                new Reservation("c", "9", 1430, 1450, 1),
                new Reservation("d", "2", 1450, 1460, 4)
            };
            var original = (Reservation[])bookings.Clone();
            var first = Check(Load | CargoFit.Feature.Refrigeration, stock, bookings, 2);
            var second = Check(Load, stock, bookings, 2);
            Assert.AreEqual(Status.Ready, first.Status);
            CollectionAssert.AreEqual(new[] { ("10", 5), ("2", 4), ("9", 1) }, first.Plan.Peaks);
            CollectionAssert.AreEqual(new[] { ("10", 3), ("2", 4) }, first.Plan.Deliveries);
            CollectionAssert.AreEqual(first.Plan.Peaks, second.Plan.Peaks);
            CollectionAssert.AreEqual(first.Plan.Deliveries, second.Plan.Deliveries);
            CollectionAssert.AreEqual(original, bookings);
            Assert.AreEqual("9", stock[0].SizeId);
        }

        [TestCase(3, 12, 4)]
        [TestCase(3, 13, 2)]
        [TestCase(0, 10, 2)]
        public void ReuseAtReadyMinute(int prep, int start, int peak)
        {
            var result = Check(Load, new[] { new Stock("A", 2) }, new[] {
                new Reservation("next", "A", start, 20, 2),
                new Reservation("first", "A", 0, 10, 2)
            }, prep);
            Assert.AreEqual(peak, result.Plan.Peaks[0].Pairs);
            Assert.AreEqual(peak == 2 ? 0 : 1, result.Plan.Deliveries.Count);
        }

        [Test]
        public void NoSubstitutionOrPartialPlan()
        {
            var result = Check(Load, new[] { new Stock("A", 0, 1), new Stock("B", 9) },
                new[] { new Reservation("x", "A", 0, 1, 2) }, 0);
            Assert.AreEqual(Status.Infeasible, result.Status);
            Assert.IsNull(result.Plan);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase((CargoFit.Feature)8, Status.Unknown)]
        [TestCase(CargoFit.Feature.None, Status.Incompatible)]
        public void CargoFirst(CargoFit.Feature? declared, Status expected)
        {
            var result = Check(declared, null, null, -1);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void InvalidInputsNeverProducePlans()
        {
            var s = new Stock("A", 0);
            var r = new Reservation("x", "A", 0, 1, 1);
            void Invalid(Stock[] stock, Reservation[] bookings, long prep = 0)
            {
                var result = Check(Load, stock, bookings, prep);
                Assert.AreEqual(Status.InvalidData, result.Status);
                Assert.IsNull(result.Plan);
            }
            var sizes = new[] { s };
            var rows = new[] { r };
            Invalid(null, rows);
            Invalid(sizes, null);
            Invalid(sizes, rows, -1);
            Invalid(new[] { s, s }, rows);
            Invalid(new[] { default(Stock) }, rows);
            Invalid(new[] { new Stock("A", -1) }, rows);
            Invalid(new[] { new Stock("A", 0, -1) }, rows);
            Invalid(sizes, new[] { r, r });
            Invalid(sizes, new[] { new Reservation(" ", "A", 0, 1, 1) });
            Invalid(sizes, new[] { new Reservation("x", "a", 0, 1, 1) });
            Invalid(sizes, new[] { new Reservation("x", null, 0, 1, 1) });
            Invalid(sizes, new[] { new Reservation("x", "A", -1, 1, 1) });
            Invalid(sizes, new[] { new Reservation("x", "A", 1, 1, 1) });
            Invalid(sizes, new[] { new Reservation("x", "A", 0, 1, 0) });
            Invalid(sizes, rows, long.MaxValue);
            Invalid(sizes, new[] { r, new Reservation("y", "A", 0, 1, int.MaxValue) });
        }

        [Test]
        public void MaximumValuesAndIdleSize()
        {
            var result = Check(Load, new[] { new Stock("A", 0), new Stock("B", 0) },
                new[] { new Reservation("x", "A", 0, 1, int.MaxValue) }, long.MaxValue - 1);
            Assert.AreEqual(int.MaxValue, result.Plan.Deliveries[0].Pairs);
            Assert.AreEqual(0, result.Plan.Peaks[1].Pairs);
        }
    }
}
