using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.GritShiftCapacity.Status;

namespace Game.Tests.EditMode
{
    public class B3515Tests
    {
        // WORKING_VALUE
        [TestCase("S", Feature.LooseBulk, 100, 150, 10, 40, 100, 10, Status.Success, 1, 10)]
        [TestCase("S", Feature.LooseBulk, 100, 109, 10, 40, 100, 10, Status.NoPlan, 0, 0)]
        [TestCase("S", Feature.LooseBulk, 100, 149, 10, 40, 100, 10, Status.NoPlan, 0, 0)]
        [TestCase("S", Feature.LooseBulk, 100, 110, 10, 40, 100, 10, Status.NoPlan, 0, 0)]
        [TestCase("S", Feature.LooseBulk, 100, 239, 10, 40, 100, 10, Status.Success, 3, 30)]
        [TestCase("S", Feature.LooseBulk, 100, 400, 10, 40, 29, 10, Status.Success, 2, 20)]
        [TestCase("S", Feature.LooseBulk, 100, 400, 10, 40, 9, 10, Status.NoPlan, 0, 0)]
        [TestCase("S", Feature.LooseBulk, 100, 400, 10, 40, 0, 10, Status.NoPlan, 0, 0)]
        [TestCase("S", Feature.LooseBulk, 100, 140, 0, 40, 10, 10, Status.Success, 1, 10)]
        [TestCase("S", Feature.LooseBulk, 100, 99, 10, 40, 100, 10, Status.InvalidInput, 0, 0)]
        [TestCase("S", Feature.LooseBulk, 100, 150, 10, 40, -1, 10, Status.InvalidInput, 0, 0)]
        [TestCase("S", Feature.LooseBulk, 100, 150, 10, 40, 100, 0, Status.InvalidInput, 0, 0)]
        [TestCase("S", Feature.LooseBulk, 100, 150, 10, 40, 100, -1, Status.InvalidInput, 0, 0)]
        [TestCase("S", Feature.LooseBulk, 100, 150, 10, 0, 100, 10, Status.InvalidInput, 0, 0)]
        [TestCase("S", Feature.LooseBulk, 100, 150, 10, -1, 100, 10, Status.InvalidInput, 0, 0)]
        [TestCase("S", Feature.LooseBulk, 100, 150, -1, 40, 100, 10, Status.InvalidInput, 0, 0)]
        [TestCase("S", Feature.LooseBulk, -1, 150, 10, 40, 100, 10, Status.InvalidInput, 0, 0)]
        [TestCase("", Feature.LooseBulk, 100, 150, 10, 40, 100, 10, Status.InvalidInput, 0, 0)]
        [TestCase(" ", Feature.LooseBulk, 100, 150, 10, 40, 100, 10, Status.InvalidInput, 0, 0)]
        [TestCase("S", null, 100, 150, 10, 0, 100, 10, Status.Unknown, 0, 0)]
        [TestCase("S", Feature.Pallets, 100, 150, 10, 0, 100, 10, Status.Incompatible, 0, 0)]
        [TestCase("S", Feature.LooseBulk, 0, long.MaxValue, 0, 1, long.MaxValue, 1, Status.Success, long.MaxValue, long.MaxValue)]
        [TestCase("S", Feature.LooseBulk, 0, long.MaxValue, 0, 1, long.MaxValue, long.MaxValue, Status.Success, 1, long.MaxValue)]
        public void FullCycles(string id, Feature? declared, long now, long end, long garage,
            long cycle, long stock, long payload, Status expected, long count, long mass)
        {
            var result = GritShiftCapacity.Calculate(id, declared, now, end, garage, cycle, stock, payload);
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual(count, result.Cycles);
            Assert.AreEqual(mass, result.MassKg);
        }
    }
}
