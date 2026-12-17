using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.DairyCrates.Outcome;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public class B2605Tests
    {
        private const Feature Full = Feature.Pallets | Feature.Refrigeration;

        // WORKING_VALUE: all fixture inputs, masses in grams.
        [Test]
        public void PickupLimitsAndFit()
        {
            Check(null, 40, 3, 10, 1500, 38999, Verdict.Unknown, Outcome.Unknown, null, null);
            Check(Feature.Pallets, 40, 3, 10, 1500, 38999, Verdict.Incompatible, Outcome.Incompatible, null, null);
            Check(Full, 40, 3, 10, 1500, 38999, Verdict.Compatible, Outcome.Success, 25, 15);
            Check(Full, 40, 3, 10, 1500, 39000, Verdict.Compatible, Outcome.Success, 26, 14);
            Check(Full, 40, 3, 10, 1500, 60000, Verdict.Compatible, Outcome.Success, 30, 10);
            Check(Full, 2, 3, 10, 1500, 60000, Verdict.Compatible, Outcome.Success, 2, 0);
            Check(Full, 2, 3, 10, 1500, 1499, Verdict.Compatible, Outcome.NoCapacity, 0, 2);
            Check(Full, 2, 0, 10, 1500, 60000, Verdict.Compatible, Outcome.NoCapacity, 0, 2);
            Check(Full, 0, 0, 10, 1500, 0, Verdict.Compatible, Outcome.Success, 0, 0);
            Check(Full, int.MaxValue, int.MaxValue, int.MaxValue, 1, long.MaxValue,
                Verdict.Compatible, Outcome.Success, int.MaxValue, 0);
        }

        [Test]
        public void RejectsInvalidInputs()
        {
            Check(Full, -1, 1, 1, 1, 1, Verdict.Compatible, Outcome.InvalidInput, null, null);
            Check(Full, 1, -1, 1, 1, 1, Verdict.Compatible, Outcome.InvalidInput, null, null);
            Check(Full, 1, 1, 0, 1, 1, Verdict.Compatible, Outcome.InvalidInput, null, null);
            Check(Full, 1, 1, 1, 0, 1, Verdict.Compatible, Outcome.InvalidInput, null, null);
            Check(Full, 1, 1, 1, 1, -1, Verdict.Compatible, Outcome.InvalidInput, null, null);
        }

        private static void Check(Feature? declared, int stock, int slots, int stack, int grams,
            long payload, Verdict fit, Outcome status, int? pickup, int? remaining)
        {
            var before = CargoFit.Check(Full, declared);
            var result = DairyCrates.Calculate(declared, stock, slots, stack, grams, payload);
            Assert.AreEqual(fit, before.Status);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(pickup, result.Pickup);
            Assert.AreEqual(remaining, result.Remaining);
        }
    }
}
