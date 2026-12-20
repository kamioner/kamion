using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LetterpressInkTins;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic capacities and demands in grams.
    public class B9407Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MinimumAndRemaindersAreRepeatableWithoutMutatingInputs()
        {
            var colors = new[] { ("a", 100L), ("Z", 60L), ("b", 50L) };
            var stops = new[] { ("a", 230L), ("Z", 125L), ("a", 20L), ("Z", 70L) };
            var first = Calculate(Pallets, colors, stops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(7L, first.Plan.TotalTins);
            CollectionAssert.AreEqual(new[] { ("Z", 4L, 45L), ("a", 3L, 50L), ("b", 0L, 0L) },
                first.Plan.ByColor);
            var again = Calculate(Pallets, colors, stops);
            CollectionAssert.AreEqual(first.Plan.ByColor, again.Plan.ByColor);
            Assert.AreEqual(first.Plan.TotalTins, again.Plan.TotalTins);
            CollectionAssert.AreEqual(new[] { ("a", 100L), ("Z", 60L), ("b", 50L) }, colors);
            CollectionAssert.AreEqual(new[] { ("a", 230L), ("Z", 125L), ("a", 20L), ("Z", 70L) }, stops);
        }

        [Test]
        public void OtherColorDoesNotConsumeExactRemainder()
        {
            var plan = Calculate(Pallets, new[] { ("A", 100L), ("B", 80L) },
                new[] { ("A", 65L), ("B", 80L), ("A", 35L) }).Plan;
            Assert.AreEqual(2L, plan.TotalTins);
            CollectionAssert.AreEqual(new[] { ("A", 1L, 0L), ("B", 1L, 0L) }, plan.ByColor);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Calculate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var incompatible = Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndUsage()
        {
            var valid = new[] { ("A", 1L) };
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, valid));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, valid, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { ("A", 1L), ("A", 2L) }, valid));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { (" ", 1L) }, valid));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { ("A", 0L) }, valid));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, valid, new[] { ("a", 1L) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, valid, new[] { ("A", 0L) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, valid, new[] { ("A", -1L) }));
        }

        [Test]
        public void LargeMassFitsButTinCountCannotWrap()
        {
            var plan = Calculate(Pallets, new[] { ("A", long.MaxValue - 1) },
                new[] { ("A", long.MaxValue) }).Plan;
            Assert.AreEqual(2L, plan.TotalTins);
            Assert.AreEqual(long.MaxValue - 2, plan.ByColor[0].RemainingG);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, new[] { ("A", 1L), ("B", 1L) },
                new[] { ("A", long.MaxValue), ("B", 1L) }));
        }
    }
}
