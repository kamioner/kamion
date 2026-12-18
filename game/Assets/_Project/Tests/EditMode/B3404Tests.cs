using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Game.Gameplay;
using static Game.Gameplay.GritBinLoad;
using static Game.Gameplay.GritBinLoad.Outcome;
using static Game.Gameplay.GritBinLoad.Limit;

namespace Game.Tests.EditMode
{
    public class B3404Tests
    {
        private const Feature Bulk = Feature.LooseBulk;

        // WORKING_VALUE
        [TestCase("A", 900, 200, 800, 1000, 1000, Bulk, Planned, 600, 300, Mass)]
        [TestCase("A", 900, 200, 800, 400, 1500, Bulk, Planned, 600, 300, Mass | Volume)]
        [TestCase("A", 900, 200, 800, 399, 1500, Bulk, Planned, 598, 302, Volume)]
        [TestCase("A", 500, 200, 800, 400, 1500, Bulk | Feature.Pallets, Planned, 500, 0, Order)]
        [TestCase("A", 600, 200, 800, 400, 1500, Bulk, Planned, 600, 0, Order | Mass | Volume)]
        [TestCase("A", 1, 200, 800, 1, 999, Bulk, NoCapacity, 0, 1, Volume)]
        [TestCase("A", 1, 201, 200, 1, 1000, Bulk, NoCapacity, 0, 1, Mass)]
        [TestCase("A", 1, 200, 200, 0, 1000, Bulk, NoCapacity, 0, 1, Mass | Volume)]
        [TestCase("A", int.MaxValue, 0, int.MaxValue, int.MaxValue, int.MaxValue, Bulk, Planned, int.MaxValue, 0, Order | Mass)]
        [TestCase("A", 900, 200, 800, 400, 1500, null, Unknown, 0, 900, None)]
        [TestCase("A", 900, 200, 800, 400, 1500, (Feature)128, Unknown, 0, 900, None)]
        [TestCase("A", 900, 200, 800, 400, 1500, Feature.None, Incompatible, 0, 900, None)]
        [TestCase(null, 900, 200, 800, 400, 1500, Bulk, InvalidInput, 0, 0, None)]
        [TestCase("A", 0, 200, 800, 400, 1500, Bulk, InvalidInput, 0, 0, None)]
        [TestCase("A", 900, -1, 800, 400, 1500, Bulk, InvalidInput, 0, 0, None)]
        [TestCase("A", 900, 200, -1, 400, 1500, Bulk, InvalidInput, 0, 0, None)]
        [TestCase("A", 900, 200, 800, -1, 1500, Bulk, InvalidInput, 0, 0, None)]
        [TestCase("A", 900, 200, 800, 400, 0, Bulk, InvalidInput, 0, 0, None)]
        [TestCase("  ", 900, 200, 800, 400, 1500, Bulk, InvalidInput, 0, 0, None)]
        [TestCase("A", -1, 200, 800, 400, 1500, Bulk, InvalidInput, 0, 0, None)]
        public void PlanSingleTrip(string id, int order, int tare, int gross, int litres, int density,
            Feature? declared, Outcome status, int load, int remaining, Limit binding)
        {
            var result = Plan(id, order, tare, gross, litres, density, declared);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(load, result.LoadKg);
            Assert.AreEqual(remaining, result.RemainingKg);
            Assert.AreEqual(binding, result.Binding);
        }
    }
}
