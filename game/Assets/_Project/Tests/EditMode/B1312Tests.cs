using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OfferFuelStatus;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic PLN, km and consumption.
    public class B1312Tests
    {
        static void Check(decimal goal, double? rate, decimal limit, decimal? spare, OfferFuelStatus status)
        {
            var margin = OfferMargin.Calculate(100m, 100, 0, rate, 5m);
            var result = OfferFuelCeiling.Calculate(margin, goal);
            Assert.That(result.LimitPln, Is.EqualTo(limit));
            Assert.That(result.HeadroomPln, Is.EqualTo(spare));
            Assert.That(result.Status, Is.EqualTo(status));
        }

        [Test]
        public void ExceededLimitAndImpossibleTargetAreDistinct()
        {
            Check(30m, 15, 70m, -5m, OverLimit);
            Check(101m, 15, -1m, -76m, UnreachableTarget);
        }

        [Test]
        public void MissingEstimateLeavesLimitKnownAndHeadroomUnknown()
        {
            Check(30m, null, 70m, null, MissingEstimate);
            Check(101m, null, -1m, null, UnreachableTarget);
        }

        [Test]
        public void ExactLimitAndPositiveHeadroomMeetTarget()
        {
            Check(30m, 14, 70m, 0m, WithinLimit);
            Check(30.01m, 13.99, 69.99m, 0.04m, WithinLimit);
        }

        [Test]
        public void EmptyInputReturnsNoResults()
        {
            Assert.That(OfferFuelCeiling.CalculateAll(System.Array.Empty<OfferMargin>(), 30m), Is.Empty);
        }

        [Test]
        public void EqualHeadroomPreservesOrderAndInput()
        {
            var input = new[] {
                OfferMargin.Calculate(105m, 100, 0, 16, 5m),
                OfferMargin.Calculate(100m, 100, 0, 15, 5m)
            };
            var before = (OfferMargin[])input.Clone();
            var rows = OfferFuelCeiling.CalculateAll(input, 30m);
            Assert.That(rows.Length, Is.EqualTo(2));
            Assert.That(rows[0].LimitPln, Is.EqualTo(75m));
            Assert.That(rows[1].LimitPln, Is.EqualTo(70m));
            Assert.That(rows[0].HeadroomPln, Is.EqualTo(-5m));
            Assert.That(rows[1].HeadroomPln, Is.EqualTo(-5m));
            Assert.That(input, Is.EqualTo(before));
        }
    }
}
