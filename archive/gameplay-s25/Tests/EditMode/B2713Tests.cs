using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.GrainDrying.Outcome;

namespace Game.Tests.EditMode
{
    public class B2713Tests
    {
        // WORKING_VALUE
        [TestCase(900, 2000, 1000, Feature.LooseBulk, Outcome.Success, 800, 100)]
        [TestCase(901, 2000, 1000, Feature.LooseBulk, Outcome.Success, 800, 101)]
        [TestCase(900, 900, 1000, Feature.LooseBulk, Outcome.Success, 900, 0)]
        [TestCase(900, 1000, 1000, Feature.LooseBulk, Outcome.Success, 900, 0)]
        [TestCase(int.MaxValue, 1, 0, Feature.LooseBulk, Outcome.Success, 2147268898, 214749)]
        [TestCase(1, 1, 0, Feature.LooseBulk, Outcome.NoSolution, null, null)]
        [TestCase(0, 1, 0, Feature.LooseBulk, Outcome.InvalidInput, null, null)]
        [TestCase(-1, 1, 0, Feature.LooseBulk, Outcome.InvalidInput, null, null)]
        [TestCase(900, -1, 0, Feature.LooseBulk, Outcome.InvalidInput, null, null)]
        [TestCase(900, 10000, 0, Feature.LooseBulk, Outcome.InvalidInput, null, null)]
        [TestCase(900, 1, -1, Feature.LooseBulk, Outcome.InvalidInput, null, null)]
        [TestCase(900, 1, 10000, Feature.LooseBulk, Outcome.InvalidInput, null, null)]
        [TestCase(900, 2000, 1000, null, Outcome.Unknown, null, null)]
        [TestCase(900, 2000, 1000, Feature.None, Outcome.Incompatible, null, null)]
        [TestCase(0, -1, -1, (Feature)8, Outcome.Unknown, null, null)]
        public void Calculate_ReturnsExpectedDelivery(int kg, int moisture, int target, Feature? declared,
            Outcome expected, int? finalKg, int? lossKg)
        {
            var result = GrainDrying.Calculate(kg, moisture, target, declared);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.FinalKg, Is.EqualTo(finalKg));
            Assert.That(result.LossKg, Is.EqualTo(lossKg));
        }
    }
}
