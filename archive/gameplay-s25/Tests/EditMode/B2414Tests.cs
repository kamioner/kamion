using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.RailStorage.Status;

// WORKING_VALUE: fictional scenario and boundary probes.
namespace Game.Tests.EditMode
{
    public class B2414Tests
    {
        [TestCase(Pallets, 100L, 130L, 30L, 15L, 125L, Quoted, 0L, 0L)]
        [TestCase(Pallets, 100L, 131L, 30L, 15L, 125L, Quoted, 1L, 125L)]
        [TestCase(Pallets, 100L, 145L, 30L, 15L, 125L, Quoted, 1L, 125L)]
        [TestCase(Pallets, 100L, 146L, 30L, 15L, 125L, Quoted, 2L, 250L)]
        [TestCase(Pallets, 100L, 100L, 30L, 15L, 125L, Quoted, 0L, 0L)]
        [TestCase(null, 100L, 146L, 30L, 15L, 125L, Unknown, null, null)]
        [TestCase(None, 100L, 146L, 30L, 15L, 125L, Incompatible, null, null)]
        [TestCase(Pallets, 100L, null, 30L, 15L, 125L, NoSolution, null, null)]
        [TestCase(Pallets, 100L, 99L, 30L, 15L, 125L, InvalidInput, null, null)]
        [TestCase(Pallets, 0L, 1L, 0L, 0L, 125L, InvalidInput, null, null)]
        [TestCase(Pallets, 0L, 1L, 0L, 1L, -1L, InvalidInput, null, null)]
        [TestCase(Pallets, 0L, 2L, 0L, 1L, long.MaxValue, Overflow, null, null)]
        [TestCase(Pallets, 0L, long.MaxValue, 0L, 1L, 1L, Quoted, long.MaxValue, long.MaxValue)]
        [TestCase(Pallets, 1L, long.MaxValue, long.MaxValue, 2L, 125L, Quoted, 0L, 0L)]
        public void QuoteChecksCargoAndChargesStartedUnits(CargoFit.Feature? declared, long ready, long? pickup,
            long free, long duration, long rate, RailStorage.Status expected, long? units, long? cost)
        {
            var result = RailStorage.Quote(declared, ready, pickup, free, duration, rate);
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual(units, result.Units);
            Assert.AreEqual(cost, result.TotalGrosze);
        }
    }
}
