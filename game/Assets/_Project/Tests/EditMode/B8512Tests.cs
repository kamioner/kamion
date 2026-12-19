using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RailExpoRuns;

namespace Game.Tests.EditMode
{
    // Fikcyjne dane scenariusza WORKING_VALUE.
    public sealed class B8512Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TwoShortRunsWinAtExactReadyAndResetBoundaries()
        {
            var runs = new[] { new Run("A", 125, 140, 7), new Run("long", 100, 140, 12),
                new Run("late", 99, 110, 30), new Run("Z", 100, 120, 6) };
            var plan = Select(Pallets, 100, 5, runs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Fit);
            Assert.AreEqual(Outcome.Scheduled, plan.Status);
            CollectionAssert.AreEqual(new[] { "Z", "A" }, plan.Result.SelectedIds);
            Assert.AreEqual(42L, plan.Result.LostSeats);
            var tighter = Select(Pallets, 100, 6, runs);
            CollectionAssert.AreEqual(new[] { "long" }, tighter.Result.SelectedIds);
            Assert.AreEqual(43L, tighter.Result.LostSeats);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndInputIsUnchanged()
        {
            var runs = new[] { new Run("a", 1440, 1445, 2), new Run("Z", 1441, 1450, 2),
                new Run("start", 1430, 1440, 1) };
            var copy = (Run[])runs.Clone();
            var expected = new[] { "start", "Z" };
            CollectionAssert.AreEqual(expected, Select(Pallets, 0, 0, runs).Result.SelectedIds);
            CollectionAssert.AreEqual(expected, Select(Pallets, 0, 0, runs).Result.SelectedIds);
            CollectionAssert.AreEqual(copy, runs);
            System.Array.Reverse(copy);
            CollectionAssert.AreEqual(expected, Select(Pallets, 0, 0, copy).Result.SelectedIds);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            CheckBlocked(null, CargoFit.Verdict.Unknown);
            CheckBlocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            CheckBlocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        static void CheckBlocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Select(declared, -1, -1, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void RejectsMalformedDefinitionsEvenBeforeReadiness()
        {
            var run = new Run("X", 0, 1, 1);
            Invalid(0, 0, null);
            Invalid(-1, 0, run);
            Invalid(0, -1, run);
            Invalid(2, 0, run, new Run("X", 2, 3, 1));
            Invalid(0, 0, new Run(" ", 0, 1, 1));
            Invalid(0, 0, new Run("X", -1, 1, 1));
            Invalid(0, 0, new Run("X", 1, 1, 1));
            Invalid(0, 0, new Run("X", 2, 1, 1));
            Invalid(0, 0, new Run("X", 0, 1, -1));
        }

        static void Invalid(long ready, long reset, params Run[] runs)
        {
            var result = Select(Pallets, ready, reset, runs);
            Assert.AreEqual(Outcome.Invalid, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void AllMissedIsInfeasible()
        {
            var missed = Select(Pallets, 11, 0, new[] { new Run("X", 10, 12, 4) });
            Assert.AreEqual(Outcome.Infeasible, missed.Status);
            Assert.IsEmpty(missed.Result.SelectedIds);
            Assert.AreEqual(4L, missed.Result.LostSeats);
            Assert.AreEqual(Outcome.Infeasible, Select(Pallets, 0, 0, new Run[0]).Status);
        }

        [Test]
        public void LargeResetAndSeatTotalsDoNotWrap()
        {
            var runs = new[] { new Run("A", 0, 1, int.MaxValue), new Run("B", 1, 2, int.MaxValue),
                new Run("C", 2, long.MaxValue, int.MaxValue) };
            var result = Select(Pallets, 0, long.MaxValue, runs).Result;
            CollectionAssert.AreEqual(new[] { "A" }, result.SelectedIds);
            Assert.AreEqual(2L * int.MaxValue, result.LostSeats);
            Assert.AreEqual(0L, Select(Pallets, 0, 0, runs).Result.LostSeats);
        }
    }
}
