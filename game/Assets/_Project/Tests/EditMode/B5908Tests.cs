using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlazeHoistTrips;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses in grams and hoist limits.
    public class B5908Tests
    {
        private const CargoFit.Feature Allowed = CargoFit.Feature.Pallets;

        [Test]
        public void ClosesAtFirstExcessWithoutBackfillingAndRepeats()
        {
            var input = new[] { new Pallet("Z", 6), new Pallet("A", 5),
                new Pallet("a", 4), new Pallet("B", 1) };
            var original = (Pallet[])input.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Plan(Allowed | CargoFit.Feature.Refrigeration, input, 2, 10);
                Assert.That(result.Verdict, Is.EqualTo(CargoFit.Verdict.Compatible));
                Assert.That(result.OverweightId, Is.Null);
                Assert.That(result.Trips.Count, Is.EqualTo(3));
                Assert.That(result.Trips[0].PalletIds, Is.EqualTo(new[] { "Z" }));
                Assert.That(result.Trips[0].MassGrams, Is.EqualTo(6));
                Assert.That(result.Trips[1].PalletIds, Is.EqualTo(new[] { "A", "a" }));
                Assert.That(result.Trips[1].MassGrams, Is.EqualTo(9));
                Assert.That(result.Trips[2].PalletIds, Is.EqualTo(new[] { "B" }));
                Assert.That(result.Trips[2].MassGrams, Is.EqualTo(1));
                Assert.That(input, Is.EqualTo(original));
            }
        }

        [Test]
        public void ExactCapacityThenOneMoreGramDoesNotOverflow()
        {
            var input = new[] { new Pallet("X", long.MaxValue - 1), new Pallet("Y", 1), new Pallet("Z", 1) };
            var trips = Plan(Allowed, input, 3, long.MaxValue).Trips;
            Assert.That(trips.Count, Is.EqualTo(2));
            Assert.That(trips[0].MassGrams, Is.EqualTo(long.MaxValue));
            Assert.That(trips[0].PalletIds, Is.EqualTo(new[] { "X", "Y" }));
            Assert.That(trips[1].PalletIds, Is.EqualTo(new[] { "Z" }));
        }

        [Test]
        public void FirstOverweightCancelsWholePlan()
        {
            var result = Plan(Allowed, new[] { new Pallet("P", 10), new Pallet("Z", 11),
                new Pallet("A", 12) }, 1, 10);
            Assert.That(result.Verdict, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.OverweightId, Is.EqualTo("Z"));
            Assert.That(result.Trips, Is.Null);
        }

        [Test]
        public void EmptyDeliveryNeedsNoTrips()
        {
            Assert.That(Plan(Allowed, Array.Empty<Pallet>(), 1, 1).Trips, Is.Empty);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(9, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void ChecksFitBeforeValidation(int? flags, CargoFit.Verdict expected)
        {
            var result = Plan((CargoFit.Feature?)flags, null, 0, 0);
            Assert.That(result.Verdict, Is.EqualTo(expected));
            Assert.That(result.Trips, Is.Null);
            Assert.That(result.OverweightId, Is.Null);
        }

        [Test]
        public void RejectsInvalidManifestEvenAfterOverweight()
        {
            Assert.Throws<ArgumentNullException>(() => Plan(Allowed, null, 1, 1));
            foreach (var id in new[] { null, "", " ", "P" })
                Assert.Throws<ArgumentException>(() =>
                    Plan(Allowed, new[] { new Pallet("P", 2), new Pallet(id, 1) }, 1, 1));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void RejectsNonPositiveLimitsAndMass(int value)
        {
            var input = new[] { new Pallet("P", 1) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Allowed, input, value, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Allowed, input, 1, value));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Allowed, new[] { new Pallet("P", value) }, 1, 1));
        }
    }
}
