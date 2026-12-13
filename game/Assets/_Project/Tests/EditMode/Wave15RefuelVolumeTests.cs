using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class Wave15RefuelVolumeTests
    {
        // WORKING_VALUE: synthetic tank levels and requests in litres.
        [TestCase(100, 0, 25, 25, 25)]
        [TestCase(100, 32.25, 12.5, 12.5, 44.75)]
        [TestCase(100, 80, 20, 20, 100)]
        [TestCase(100, 99.75, 20, 0.25, 100)]
        [TestCase(100, 100, 10, 0, 100)]
        [TestCase(100, 30, -10, 0, 30)]
        [TestCase(100, 30, 0, 0, 30)]
        [TestCase(0, 0, 10, 0, 0)]
        public void Calculate_ReturnsActualAdditionAndFinalLevel(
            double capacity, double current, double request, double expectedAdded, double expectedFinal)
        {
            var result = RefuelVolume.Calculate(capacity, current, request);

            Assert.That(result.AddedLitres, Is.EqualTo(expectedAdded));
            Assert.That(result.FinalLitres, Is.EqualTo(expectedFinal));
        }
    }
}
