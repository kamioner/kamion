using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.PotatoGradeSplit.Status;

namespace Game.Tests
{
    public sealed class B3912Tests
    {
        // WORKING_VALUE: all sample masses and tolerances are in grams.
        [TestCase(1000, 0, 0, Status.WithinTolerance)]
        [TestCase(1005, 5, 5, Status.WithinTolerance)]
        [TestCase(995, 5, -5, Status.WithinTolerance)]
        [TestCase(1006, 5, 6, Status.OutsideTolerance)]
        [TestCase(994, 5, -6, Status.OutsideTolerance)]
        [TestCase(999, 0, -1, Status.OutsideTolerance)]
        public void CompatibleReturnsSignedDifference(int net, int tolerance, int expected, Status state)
        {
            var result = PotatoGradeSplit.Check(Feature.Pallets | Feature.Refrigeration,
                net, 700, 250, 50, tolerance);
            Assert.That(result.State, Is.EqualTo(state));
            Assert.That(result.DifferenceGrams, Is.EqualTo((long)expected));
        }

        [TestCase(-1L, 0L, 0L, 0L, 0L)]
        [TestCase(0L, -1L, 0L, 0L, 0L)]
        [TestCase(0L, 0L, -1L, 0L, 0L)]
        [TestCase(0L, 0L, 0L, -1L, 0L)]
        [TestCase(0L, 0L, 0L, 0L, long.MinValue)]
        [TestCase(long.MaxValue, long.MaxValue, 1L, 0L, 0L)]
        [TestCase(long.MaxValue, long.MaxValue - 1, 1L, 1L, 0L)]
        public void InvalidDataHasNoBalance(long net, long edible, long industrial, long waste, long tolerance)
        {
            var result = PotatoGradeSplit.Check(Feature.Pallets, net, edible, industrial, waste, tolerance);
            Assert.That(result.State, Is.EqualTo(Status.InvalidData));
            Assert.That(result.DifferenceGrams, Is.Null);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase((Feature)8, Status.Unknown)]
        [TestCase(Feature.None, Status.Incompatible)]
        [TestCase(Feature.LooseBulk, Status.Incompatible)]
        public void CargoVerdictPrecedesMassChecks(Feature? declared, Status state)
        {
            var result = PotatoGradeSplit.Check(declared, -1, long.MaxValue, 1, 1, -1);
            Assert.That(result.State, Is.EqualTo(state));
            Assert.That(result.DifferenceGrams, Is.Null);
        }

        [TestCase(0L, long.MaxValue, -long.MaxValue)]
        [TestCase(long.MaxValue, 0L, long.MaxValue)]
        public void MaximumToleranceIncludesBothExtremes(long net, long waste, long expected)
        {
            var result = PotatoGradeSplit.Check(Feature.Pallets, net, 0, 0, waste, long.MaxValue);
            Assert.That(result.State, Is.EqualTo(Status.WithinTolerance));
            Assert.That(result.DifferenceGrams, Is.EqualTo(expected));
        }
    }
}
