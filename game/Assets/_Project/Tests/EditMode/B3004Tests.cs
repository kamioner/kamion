using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;
using Outcome = Game.Gameplay.BikeRackPitch.Outcome;

// WORKING_VALUE
namespace Game.Tests.EditMode
{
    using NUnit.Framework;

    public class B3004Tests
    {
        [TestCase(Feature.Pallets, Verdict.Compatible, 1200, 100, 100, 250, Outcome.Success, 5L, 1100)]
        [TestCase(Feature.Pallets, Verdict.Compatible, 1200, 100, 100, 300, Outcome.Success, 4L, 1000)]
        [TestCase(Feature.Pallets, Verdict.Compatible, 500, 200, 300, 75, Outcome.Success, 1L, 200)]
        [TestCase(Feature.Pallets, Verdict.Compatible, 499, 200, 300, 75, Outcome.NoSolution, 0L, null)]
        [TestCase(Feature.Pallets, Verdict.Compatible, 0, int.MaxValue, int.MaxValue, 1, Outcome.NoSolution, 0L, null)]
        [TestCase(Feature.Pallets, Verdict.Compatible, int.MaxValue, 0, 0, 1, Outcome.Success, 2147483648L, int.MaxValue)]
        [TestCase(Feature.Pallets, Verdict.Compatible, -1, 0, 0, 1, Outcome.InvalidInput, 0L, null)]
        [TestCase(Feature.Pallets, Verdict.Compatible, 1, -1, 0, 1, Outcome.InvalidInput, 0L, null)]
        [TestCase(Feature.Pallets, Verdict.Compatible, 1, 0, -1, 1, Outcome.InvalidInput, 0L, null)]
        [TestCase(Feature.Pallets, Verdict.Compatible, 1, 0, 0, 0, Outcome.InvalidInput, 0L, null)]
        [TestCase(Feature.Pallets, Verdict.Compatible, 1, 0, 0, -1, Outcome.InvalidInput, 0L, null)]
        [TestCase(null, Verdict.Unknown, 1, 0, 0, 0, Outcome.Unknown, 0L, null)]
        [TestCase(Feature.None, Verdict.Incompatible, 1, 0, 0, 0, Outcome.Incompatible, 0L, null)]
        public void CalculatesInclusivePitchAfterCargoCheck(
            Feature? declared, Verdict expectedFit, int length, int left, int right,
            int pitch, Outcome expected, long count, int? last)
        {
            Assert.That(CargoFit.Check(Feature.Pallets, declared).Status, Is.EqualTo(expectedFit));
            var result = BikeRackPitch.Calculate(declared, length, left, right, pitch);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Count, Is.EqualTo(count));
            Assert.That(result.LastMm, Is.EqualTo(last));
        }
    }
}
