using System;
using Game.Gameplay;
using NUnit.Framework;
using Drying = Game.Gameplay.PotatoDryingWindow;
using Period = Game.Gameplay.PotatoDryingWindow.Period;
using State = Game.Gameplay.PotatoDryingWindow.Status;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes.
    public class B3908Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void Check(Drying.Result result, State state, long? dried = null, long? missing = null)
        {
            Assert.AreEqual(state, result.State);
            Assert.AreEqual(dried, result.DriedMinutes);
            Assert.AreEqual(missing, result.MissingMinutes);
        }

        [Test]
        public void ClipsBothEndsSkipsGapsAndCountsOverlapOnce()
        {
            var periods = new[]
            {
                new Period("z", 50, 90), new Period("b", 15, 40),
                new Period("a", 0, 20), new Period("c", 16, 18),
                new Period("B", 15, 40), new Period("d", 60, 70),
                new Period("e", 0, 10)
            };
            var original = (Period[])periods.Clone();
            Check(Drying.Evaluate(Pallets, "lot", 10, 60, 45, periods), State.Insufficient, 40, 5);
            CollectionAssert.AreEqual(original, periods);
            Array.Reverse(periods);
            Check(Drying.Evaluate(Pallets, "lot", 10, 60, 45, periods), State.Insufficient, 40, 5);
        }

        [Test]
        public void AdjacentPeriodsMeetExactRequirement()
        {
            Check(Drying.Evaluate(Pallets | CargoFit.Feature.Refrigeration, "lot", 1, 8, 7,
                new[] { new Period("a", 1, 4), new Period("b", 4, 8) }), State.Ready, 7, 0);
        }

        [Test]
        public void FullRangeOverlapKeepsSurplusWithoutOverflow()
        {
            Check(Drying.Evaluate(Pallets, "lot", 0, long.MaxValue, 1, new[]
            {
                new Period("a", 0, long.MaxValue), new Period("b", 1, long.MaxValue)
            }), State.Ready, long.MaxValue, 0);
        }

        [Test]
        public void EmptyLogAndImmediateArrivalAreValid()
        {
            Check(Drying.Evaluate(Pallets, "lot", 0, 9, long.MaxValue, Array.Empty<Period>()),
                State.Insufficient, 0, long.MaxValue);
            Check(Drying.Evaluate(Pallets, "lot", 3, 3, 0, new[] { new Period("a", 0, 5) }),
                State.Ready, 0, 0);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Check(Drying.Evaluate(null, null, -1, 0, 0, null), State.Unknown);
            Check(Drying.Evaluate((CargoFit.Feature)9, null, -1, 0, 0, null), State.Unknown);
            Check(Drying.Evaluate(CargoFit.Feature.LooseBulk, null, -1, 0, 0, null), State.Incompatible);
        }

        [Test]
        public void RejectsInvalidLotWindowRequirementAndMissingLog()
        {
            var empty = Array.Empty<Period>();
            Check(Drying.Evaluate(Pallets, " ", 0, 1, 0, empty), State.InvalidData);
            Check(Drying.Evaluate(Pallets, "lot", -1, 1, 0, empty), State.InvalidData);
            Check(Drying.Evaluate(Pallets, "lot", 2, 1, 0, empty), State.InvalidData);
            Check(Drying.Evaluate(Pallets, "lot", 0, 1, -1, empty), State.InvalidData);
            Check(Drying.Evaluate(Pallets, "lot", 0, 1, 0, null), State.InvalidData);
        }

        [Test]
        public void ValidatesDefinitionsEvenOutsideWindow()
        {
            void Invalid(params Period[] periods) =>
                Check(Drying.Evaluate(Pallets, "lot", 10, 20, 1, periods), State.InvalidData);

            Invalid(new Period("", 0, 5));
            Invalid(new Period("a", -1, 5));
            Invalid(new Period("a", 4, 4));
            Invalid(new Period("a", 5, 4));
            Invalid(new Period("a", 10, 20), new Period("a", 30, 40));
        }
    }
}
