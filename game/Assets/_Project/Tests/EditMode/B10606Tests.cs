using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.SquashTowelPeak;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional club and bookings.
    public class B10606Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Stock Medium = new Stock("M", 4, 3);
        private static readonly Booking First = new Booking("1", "A", 1430, 1450, new Stock("M", 5, 1));

        [Test]
        public void IndependentPeaksAcrossMidnight()
        {
            var club = new[] { Medium, new Stock("S", 0, 0), new Stock("L", 3, 0) };
            var bookings = new[]
            {
                new Booking("3", "C", 1450, 1460, new Stock("M", 0, 6)),
                First,
                new Booking("2", "B", 1440, 1455, new Stock("M", 2, 2)),
                new Booking("4", "D", 1430, 1460, new Stock("L", 1, 2))
            };
            var result = Calculate(Pallets, club, bookings);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(3, result.Plan.Count);
            Assert.AreEqual(new Requirement(new Stock("L", 1, 2), new Stock("L", 0, 2)), result.Plan[0]);
            Assert.AreEqual(new Requirement(new Stock("M", 7, 8), new Stock("M", 3, 5)), result.Plan[1]);
            Assert.AreEqual(new Requirement(new Stock("S", 0, 0), new Stock("S", 0, 0)), result.Plan[2]);
            CollectionAssert.AreEqual(result.Plan, Calculate(Pallets, club, bookings).Plan);
            Assert.AreEqual(Medium, club[0]);
            Assert.AreEqual(First, bookings[1]);
        }

        [Test]
        public void ReturnBeforeIssue()
        {
            var demand = new Stock("M", long.MaxValue, 1);
            var plan = Calculate(Pallets, new[] { Medium }, new[]
            {
                new Booking("a", "A", 10, 20, demand),
                new Booking("b", "B", 0, 10, demand)
            }).Plan;
            Assert.AreEqual(demand, plan[0].Peak);
            Assert.AreEqual(new Stock("M", long.MaxValue - 4, 0), plan[0].Delivery);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Calculate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Plan);
            var blocked = Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.IsNull(blocked.Plan);
        }

        [Test]
        public void RejectsInvalidRowsAndOverflow()
        {
            var club = new[] { Medium };
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { Medium, Medium }, new[] { First }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, club, new[] { First, First }));
            foreach (var invalid in new[]
            {
                new Booking(" ", "B", 0, 1, Medium),
                new Booking("2", "", 0, 1, Medium),
                new Booking("2", "B", -1, 1, Medium),
                new Booking("2", "B", 1, 1, Medium),
                new Booking("2", "B", 0, 1, new Stock("m", 1, 0)),
                new Booking("2", "B", 0, 1, new Stock("M", -1, 1)),
                new Booking("2", "B", 0, 1, new Stock("M", 0, 0)),
                new Booking("2", "B", 1440, 1441, new Stock("M", 0, long.MaxValue))
            })
                Assert.Throws<ArgumentException>(() => Calculate(Pallets, club, new[] { First, invalid }));
        }
    }
}
