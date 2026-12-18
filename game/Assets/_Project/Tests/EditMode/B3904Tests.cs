using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.PotatoLotSample;

namespace Game.Tests.EditMode
{
    public class B3904Tests
    {
        // WORKING_VALUE: synthetic samples and equipment declarations.
        [TestCase(Feature.Pallets, 20, 1, 50, Decision.Accepted)]
        [TestCase(Feature.Pallets, 3, 1, 333, Decision.Rejected)]
        [TestCase(Feature.Pallets, 3, 1, 334, Decision.Accepted)]
        [TestCase(Feature.Pallets | Feature.LooseBulk, 10, 0, 0, Decision.Accepted)]
        [TestCase(Feature.Pallets, 0, 0, 0, Decision.NoAssessment)]
        [TestCase(Feature.Pallets, 0, 1, 1000, Decision.InvalidData)]
        [TestCase(Feature.Pallets, 4, 5, 1000, Decision.InvalidData)]
        [TestCase(Feature.Pallets, -1, 0, 10, Decision.InvalidData)]
        [TestCase(Feature.Pallets, 1, -1, 10, Decision.InvalidData)]
        [TestCase(Feature.Pallets, 0, 0, -1, Decision.InvalidData)]
        [TestCase(Feature.Pallets, 1, 1, 1001, Decision.InvalidData)]
        [TestCase(Feature.Pallets, int.MaxValue, int.MaxValue, 1000, Decision.Accepted)]
        [TestCase(Feature.Pallets, int.MaxValue, int.MaxValue, 999, Decision.Rejected)]
        [TestCase(Feature.Pallets, int.MaxValue, 1, 0, Decision.Rejected)]
        [TestCase(null, -1, 2, -1, Decision.Unknown)]
        [TestCase((Feature)9, 1, 0, 0, Decision.Unknown)]
        [TestCase(Feature.None, 1, 0, 0, Decision.Incompatible)]
        [TestCase(Feature.Refrigeration, 0, 1, 0, Decision.Incompatible)]
        public void EvaluatesLot(Feature? declared, int examined, int damaged, int limit, Decision expected)
        {
            Assert.That(Evaluate(declared, examined, damaged, limit), Is.EqualTo(expected));
        }
    }
}
