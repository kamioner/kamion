using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KayakLanding;

namespace Game.Tests.EditMode
{
    // Scenario examples are WORKING_VALUE.
    public sealed class B4710Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MergesTouchingOverloadsButKeepsGapAndInputOrder()
        {
            var stays = new[] {
                new Stay("z", 8, 10), new Stay("A", 0, 10),
                new Stay("b", 1, 4), new Stay("a", 4, 6), new Stay("c", 2, 3)
            };
            var original = (Stay[])stays.Clone();
            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, 1, stays);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(3, result.Plan.PeakOccupancy);
            Assert.AreEqual(2, result.Plan.MissingPlaces);
            Assert.AreEqual(2, result.Plan.OverCapacity.Count);
            Assert.AreEqual((1L, 6L), result.Plan.OverCapacity[0]);
            Assert.AreEqual((8L, 10L), result.Plan.OverCapacity[1]);
            CollectionAssert.AreEqual(original, stays);
        }

        [Test]
        public void PickupFreesPlaceBeforeArrival()
        {
            var plan = Evaluate(Pallets, 1, new[] {
                new Stay("a", 1440, 1441), new Stay("b", 1439, 1440)
            }).Plan;
            Assert.AreEqual(1, plan.PeakOccupancy);
            Assert.AreEqual(0, plan.MissingPlaces);
            Assert.AreEqual(0, plan.OverCapacity.Count);
        }

        [Test]
        public void ImmediatePickupNeedsNoSpace()
        {
            var plan = Evaluate(Pallets, 0, new[] { new Stay("a", 0, 0) }).Plan;
            Assert.AreEqual(0, plan.PeakOccupancy);
            Assert.AreEqual(0, plan.OverCapacity.Count);
        }

        [Test]
        public void ZeroCapacityReportsShortageThroughLastPossibleEndpoint()
        {
            var plan = Evaluate(Pallets, 0, new[] { new Stay("a", 0, long.MaxValue) }).Plan;
            Assert.AreEqual(1, plan.MissingPlaces);
            Assert.AreEqual((0L, long.MaxValue), plan.OverCapacity[0]);
        }

        [Test]
        public void EmptyLanding()
        {
            var plan = Evaluate(Pallets, int.MaxValue, Array.Empty<Stay>()).Plan;
            Assert.AreEqual(0, plan.MissingPlaces);
            Assert.AreEqual(0, plan.PeakOccupancy);
            Assert.AreEqual(0, plan.OverCapacity.Count);
        }

        [Test]
        public void CargoGatePrecedesScenarioValidation()
        {
            var unknown = Evaluate(null, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var incompatible = Evaluate(CargoFit.Feature.None, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void RejectsInvalidDefinitionsEvenForEmptyIntervals()
        {
            var a = new Stay("a", 0, 0);
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, -1, new[] { a }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 1, new[] { default(Stay) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 1, new[] { new Stay("", 0, 0) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 1, new[] { new Stay(" ", 0, 0) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 1, new[] { a, a }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, 1, new[] { new Stay("a", -1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, 1, new[] { new Stay("a", 1, 0) }));
        }
    }
}
