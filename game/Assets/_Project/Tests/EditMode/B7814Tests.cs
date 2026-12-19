using System;
using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: due 23:55, grace ends 00:05, 125 gr per 30 minutes.
    public class B7814Tests
    {
        [TestCase(1420, 0, 0)]
        [TestCase(1435, 0, 0)]
        [TestCase(1440, 0, 0)]
        [TestCase(1445, 0, 0)]
        [TestCase(1446, 1, 125)]
        [TestCase(1475, 1, 125)]
        [TestCase(1476, 2, 250)]
        [TestCase(1536, 4, 300)]
        public void ReturnAcrossMidnight(int minute, int periods, int amount)
        {
            var result = MiniGolfRental.Calculate(Feature.Pallets | Feature.Refrigeration,
                "A", 1435, minute, 10, 30, 125, 300);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(periods, result.Result.Value.StartedPeriods);
            Assert.AreEqual(amount, result.Result.Value.AmountGrosze);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void CargoCheckPrecedesValidation(Feature? declared, Verdict expected)
        {
            var result = MiniGolfRental.Calculate(declared, null, -1, -1, -1, 0, -1, -1);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Result);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void RejectsMissingId(string id)
        {
            Assert.Throws<ArgumentException>(() =>
                MiniGolfRental.Calculate(Feature.Pallets, id, 0, 1, 0, 1, 1, 1));
        }

        [TestCase(-1, 1, 0, 1, 1, 1)]
        [TestCase(0, -1, 0, 1, 1, 1)]
        [TestCase(0, 1, -1, 1, 1, 1)]
        [TestCase(0, 0, 0, 0, 1, 1)]
        [TestCase(0, 1, 0, -1, 1, 1)]
        [TestCase(0, 1, 0, 1, -1, 1)]
        [TestCase(0, 1, 0, 1, 1, -1)]
        public void RejectsInvalidRange(int due, int returned, int grace, int period, int rate, int cap)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                MiniGolfRental.Calculate(Feature.Pallets, "A", due, returned, grace, period, rate, cap));
        }

        [TestCase(0L, 1L, long.MaxValue, 300L, long.MaxValue, 300L)]
        [TestCase(0L, long.MaxValue, 5L, 5L, 1L, 5L)]
        [TestCase(long.MaxValue, 1L, 5L, 5L, 0L, 0L)]
        [TestCase(0L, 1L, 0L, 5L, long.MaxValue, 0L)]
        [TestCase(0L, 1L, 5L, 0L, long.MaxValue, 0L)]
        public void ExtremeValuesAreRepeatable(long due, long period, long rate, long cap,
            long periods, long amount)
        {
            var first = MiniGolfRental.Calculate(Feature.Pallets, "A", due, long.MaxValue,
                due, period, rate, cap);
            Assert.AreEqual(periods, first.Result.Value.StartedPeriods);
            Assert.AreEqual(amount, first.Result.Value.AmountGrosze);
            Assert.AreEqual(first, MiniGolfRental.Calculate(Feature.Pallets, "A", due,
                long.MaxValue, due, period, rate, cap));
        }
    }
}
