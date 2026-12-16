using System;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;
using Delivery = Game.Gameplay.DeliveryLedger.Delivery;
using Receipt = Game.Gameplay.FuelLedger.Receipt;

namespace Game.Tests
{
    public sealed class B1305Tests
    {
        // WORKING_VALUE. Konstruktory są internal w osobnym zestawie Game.Gameplay.
        static T Create<T>(Type[] signature, params object[] args) =>
            (T)typeof(T).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic,
                null, signature, null).Invoke(args);

        static Delivery Trip(Guid id, decimal? payment = null) =>
            Create<Delivery>(new[] { typeof(Guid), typeof(string), typeof(decimal?) }, id, "A", payment);

        static Receipt Buy(Guid trip, decimal cost) =>
            Create<Receipt>(new[] { typeof(Guid), typeof(Guid), typeof(long), typeof(decimal), typeof(decimal) },
                Guid.NewGuid(), trip, 0L, cost / 2m, 2m);

        [Test]
        public void SeparatesUnknownFromPaidAndKeepsOpenWithoutFuel()
        {
            var open = Guid.NewGuid();
            var paid = Guid.NewGuid();
            var unused = Guid.NewGuid();
            var trips = new[] { Trip(open), Trip(paid, 0m), Trip(unused) };
            var fuel = new[] { Buy(open, 4m), Buy(open, 6m), Buy(paid, 9m), Buy(Guid.NewGuid(), 2m) };
            var originalTrips = trips.Clone();
            var originalFuel = fuel.Clone();

            var result = new FuelExposureOpen(trips, fuel);

            Assert.That(result.OpenCost, Is.EqualTo(10m));
            Assert.That(result.UnmatchedCost, Is.EqualTo(2m));
            Assert.That(result.OpenDeliveries.Count, Is.EqualTo(2));
            Assert.That(result.OpenDeliveries[0].DeliveryId, Is.EqualTo(open));
            Assert.That(result.OpenDeliveries[0].Cost, Is.EqualTo(10m));
            Assert.That(result.OpenDeliveries[1].DeliveryId, Is.EqualTo(unused));
            Assert.That(result.OpenDeliveries[1].Cost, Is.EqualTo(0m));
            Assert.That(trips, Is.EqualTo(originalTrips));
            Assert.That(fuel, Is.EqualTo(originalFuel));
        }

        [Test]
        public void DecimalTiePreservesDeliveryOrder()
        {
            var first = Guid.NewGuid();
            var second = Guid.NewGuid();
            var result = new FuelExposureOpen(new[] { Trip(first), Trip(second) },
                new[] { Buy(second, 0.3m), Buy(first, 0.1m), Buy(first, 0.2m) });

            Assert.That(result.OpenCost, Is.EqualTo(0.6m));
            Assert.That(result.OpenDeliveries.Count, Is.EqualTo(2));
            Assert.That(result.OpenDeliveries[0].DeliveryId, Is.EqualTo(first));
            Assert.That(result.OpenDeliveries[1].DeliveryId, Is.EqualTo(second));
            Assert.That(result.OpenDeliveries[0].Cost, Is.EqualTo(0.3m));
            Assert.That(result.OpenDeliveries[1].Cost, Is.EqualTo(0.3m));
        }

        [Test]
        public void EmptyLedgersGiveZeroTotals()
        {
            var result = new FuelExposureOpen(Array.Empty<Delivery>(), Array.Empty<Receipt>());
            Assert.That(result.OpenDeliveries, Is.Empty);
            Assert.That(result.OpenCost, Is.EqualTo(0m));
            Assert.That(result.UnmatchedCost, Is.EqualTo(0m));
        }
    }
}
