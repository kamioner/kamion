using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2405Tests
    {
        // WORKING_VALUE: fictional terminal closes at 00:30 on day two.
        [TestCase(CargoFit.Feature.Pallets, 1370L, 1470L, 50L, 15L, 5L, RailGate.Status.OnTime, 1400L, 30L)]
        [TestCase(CargoFit.Feature.Pallets, 1400L, 1470L, 50L, 15L, 5L, RailGate.Status.OnTime, 1400L, 0L)]
        [TestCase(CargoFit.Feature.Pallets, 1401L, 1470L, 50L, 15L, 5L, RailGate.Status.TooLate, 1400L, -1L)]
        [TestCase(null, 1370L, 1470L, 50L, 15L, 5L, RailGate.Status.Unknown, null, null)]
        [TestCase(CargoFit.Feature.None, 1370L, 1470L, 50L, 15L, 5L, RailGate.Status.Incompatible, null, null)]
        [TestCase(CargoFit.Feature.Pallets, 1370L, 1470L, 50L, -1L, 5L, RailGate.Status.InvalidInput, null, null)]
        [TestCase(CargoFit.Feature.Pallets, 0L, 69L, 50L, 15L, 5L, RailGate.Status.NoSolution, null, null)]
        [TestCase(CargoFit.Feature.Pallets, 0L, long.MaxValue, long.MaxValue, long.MaxValue, long.MaxValue, RailGate.Status.NoSolution, null, null)]
        [TestCase(CargoFit.Feature.Pallets, long.MaxValue, 70L, 50L, 15L, 5L, RailGate.Status.TooLate, 0L, -long.MaxValue)]
        public void ChecksDeparture(CargoFit.Feature? declared, long now, long closesAt,
            long drive, long queue, long inspection, RailGate.Status expected,
            long? latest, long? margin)
        {
            var result = RailGate.Check(declared, now, closesAt, drive, queue, inspection);
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual(latest, result.LatestDeparture);
            Assert.AreEqual(margin, result.Margin);
        }
    }
}
