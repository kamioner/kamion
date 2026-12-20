using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArchiveLiftTrips;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic cart masses, capacities and simulation minutes.
    public sealed class B8305Tests
    {
        const CargoFit.Feature P = CargoFit.Feature.Pallets;

        [Test]
        public void FillsInOrderAcrossMidnightWithoutSkippingHeavyCart()
        {
            var queue = new[] { new Cart("z", 6), new Cart("A", 5), new Cart("a", 4),
                                new Cart("b", 1), new Cart("c", 9) };
            var original = (Cart[])queue.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Calculate(P | CargoFit.Feature.Refrigeration, queue, 2, 10, 1438, 3, 2);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.IsNull(result.OverweightId);
                Assert.AreEqual(3, result.Plan.Trips.Count);
                Assert.AreEqual("z", string.Join(",", result.Plan.Trips[0]));
                Assert.AreEqual("A,a", string.Join(",", result.Plan.Trips[1]));
                Assert.AreEqual("b,c", string.Join(",", result.Plan.Trips[2]));
                Assert.AreEqual(13L, result.Plan.DurationMinutes);
                Assert.AreEqual(1451L, result.Plan.ReadyMinute);
                CollectionAssert.AreEqual(original, queue);
            }
        }

        [Test]
        public void EmptyIsReadyAtStart()
        {
            var plan = Calculate(P, Array.Empty<Cart>(), 1, 1, 42, 3, 2).Plan;
            Assert.AreEqual(0, plan.Trips.Count);
            Assert.AreEqual(0L, plan.DurationMinutes);
            Assert.AreEqual(42L, plan.ReadyMinute);
        }

        [Test]
        public void ExactCapacityDoesNotChargeLastReturn()
        {
            var plan = Calculate(P, new[] { new Cart("a", 10) }, 1, 10, 0, 1, long.MaxValue).Plan;
            Assert.AreEqual(1, plan.Trips.Count);
            Assert.AreEqual(1L, plan.ReadyMinute);
        }

        [Test]
        public void OverweightHasNoPartialPlan()
        {
            var queue = new[] { new Cart("x", 1), new Cart("z", 11), new Cart("a", 12) };
            var result = Calculate(P, queue, 1, 10, 0, 1, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.IsNull(result.Plan);
            Assert.AreEqual("z", result.OverweightId);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = Calculate(feature, null, 0, 0, -1, 0, -1);
                Assert.AreEqual(feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible
                    : CargoFit.Verdict.Unknown, result.Fit);
                Assert.IsNull(result.Plan);
                Assert.IsNull(result.OverweightId);
            }
        }

        [Test]
        public void RejectsInvalidManifestEvenAfterOverweight()
        {
            Assert.Throws<ArgumentNullException>(() => Calculate(P, null, 1, 1, 0, 1, 0));
            foreach (var id in new[] { null, "", " ", " x", "x" })
                Assert.Throws<ArgumentException>(() => Calculate(P,
                    new[] { new Cart("x", 2), new Cart(id, 1) }, 1, 1, 0, 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(P,
                new[] { new Cart("x", 0) }, 1, 1, 0, 1, 0));
        }

        [Test]
        public void RejectsInvalidParameters()
        {
            var q = Array.Empty<Cart>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(P, q, 0, 1, 0, 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(P, q, 1, 0, 0, 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(P, q, 1, 1, -1, 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(P, q, 1, 1, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(P, q, 1, 1, 0, 1, -1));
        }

        [Test]
        public void MassComparisonIsSafeAndTimeOverflowIsRejected()
        {
            var q = new[] { new Cart("a", long.MaxValue), new Cart("b", 1) };
            Assert.AreEqual(2, Calculate(P, q, 2, long.MaxValue, 0, 1, 0).Plan.Trips.Count);
            Assert.Throws<OverflowException>(() => Calculate(P, q, 2, long.MaxValue, 0, long.MaxValue, 0));
            Assert.Throws<OverflowException>(() => Calculate(P, q, 2, long.MaxValue, 0, 1, long.MaxValue));
            Assert.Throws<OverflowException>(() => Calculate(P, q, 2, long.MaxValue, long.MaxValue, 1, 0));
        }
    }
}
