using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.QuarryVolume.Status;
using Limit = Game.Gameplay.QuarryVolume.Limit;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2502Tests
    {
        // WORKING_VALUE
        [TestCase(1001, 1500, 2000, Feature.LooseBulk, Status.Success, 1501, Limit.Volume)]
        [TestCase(1001, 1500, 1501, Feature.LooseBulk, Status.Success, 1501, Limit.Tie)]
        [TestCase(1001, 1500, 1200, Feature.LooseBulk, Status.Success, 1200, Limit.Payload)]
        [TestCase(1, 999, 2, Feature.LooseBulk, Status.NoSolution, 0, Limit.None)]
        [TestCase(1, 1000, 2, Feature.LooseBulk, Status.Success, 1, Limit.Volume)]
        [TestCase(1001, 0, 2000, Feature.LooseBulk, Status.InvalidInput, 0, Limit.None)]
        [TestCase(-1, 1500, 2000, Feature.LooseBulk, Status.InvalidInput, 0, Limit.None)]
        [TestCase(1001, 1500, 0, Feature.LooseBulk, Status.InvalidInput, 0, Limit.None)]
        [TestCase(1001, 1500, 2000, null, Status.Unknown, 0, Limit.None)]
        [TestCase(1001, 1500, 2000, Feature.None, Status.Incompatible, 0, Limit.None)]
        [TestCase(int.MaxValue, int.MaxValue, int.MaxValue, Feature.LooseBulk, Status.Success, int.MaxValue, Limit.Payload)]
        public void CalculatesWholeKilograms(int litres, int density, int payload,
            Feature? declared, Status expected, int kg, Limit limit)
        {
            var result = QuarryVolume.Calculate(litres, density, payload, declared);
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual(kg, result.LoadKg);
            Assert.AreEqual(limit, result.BindingLimit);
        }
    }
}
