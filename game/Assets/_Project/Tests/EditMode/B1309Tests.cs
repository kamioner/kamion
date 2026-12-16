using System;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;
using Delivery = Game.Gameplay.DeliveryLedger.Delivery;

namespace Game.Tests.EditMode
{
    public sealed class B1309Tests
    {
        // Konstruktor jest internal. Tworzymy wpisy WORKING_VALUE bez zapisu profilu.
        static Delivery Entry(decimal? payment, string route = "A") =>
            (Delivery)Activator.CreateInstance(typeof(Delivery),
                BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { Guid.NewGuid(), route, payment }, null);

        [Test]
        public void MixedPaymentsIgnoreOpenDelivery() =>
            Check(2, 100m, 130m, 30m, Entry(100m), Entry(null), Entry(130m));

        [Test]
        public void OpenDeliveryHasNoRange() =>
            Check(0, null, null, null, Entry(null));

        [Test]
        public void EmptyHistoryHasNoRange() =>
            Check(0, null, null, null);

        [Test]
        public void ZeroPaymentCounts() =>
            Check(1, 0m, 0m, 0m, Entry(0m));

        [Test]
        public void ExactRouteCountsTiesAndPreservesCents() =>
            Check(3, 12.34m, 12.35m, 0.01m,
                Entry(12.35m), Entry(900m, "a"), Entry(12.34m), Entry(12.35m));

        static void Check(int count, decimal? min, decimal? max, decimal? spread, params Delivery[] entries)
        {
            var before = (Delivery[])entries.Clone();
            var result = RoutePayoutRange.Calculate(entries, "A");
            Assert.That(result.PaidCount, Is.EqualTo(count));
            Assert.That(result.Minimum, Is.EqualTo(min));
            Assert.That(result.Maximum, Is.EqualTo(max));
            Assert.That(result.Spread, Is.EqualTo(spread));
            for (int i = 0; i < entries.Length; i++)
                Assert.That(entries[i], Is.SameAs(before[i]));
        }
    }
}
