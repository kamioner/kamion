using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrchardPressLoad;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic loads and limits.
    public class B3805Tests
    {
        private const CargoFit.Feature Vehicle = CargoFit.Feature.Pallets;

        private static void Check(Result result, Status outcome, int fruit = 0, int gross = 0,
            params string[] ids)
        {
            Assert.AreEqual(outcome, result.Outcome);
            Assert.AreEqual(fruit, result.FruitKg);
            Assert.AreEqual(gross, result.GrossKg);
            CollectionAssert.AreEqual(ids, result.Ids);
        }

        [Test]
        public void PairBeatsHeaviestAtBothLimitsWithoutChangingInput()
        {
            var data = new[] { new Pallet("B", 48, 55), new Pallet("H", 80, 90), new Pallet("A", 40, 45) };
            var copy = (Pallet[])data.Clone();
            Check(Select(Vehicle | CargoFit.Feature.Refrigeration, data, 2, 100), Status.Success, 88, 100, "A", "B");
            Check(Select(Vehicle, data, 1, 100), Status.Success, 80, 90, "H");
            Check(Select(Vehicle, data, 2, 99), Status.Success, 80, 90, "H");
            CollectionAssert.AreEqual(copy, data);
        }

        [Test]
        public void LowerGrossPrecedesOrdinalId()
        {
            Check(Select(Vehicle, new[] { new Pallet("A", 5, 8), new Pallet("Z", 5, 7) }, 1, 8),
                Status.Success, 5, 7, "Z");
        }

        [Test]
        public void OrdinalTieIsIndependentOfInputOrder()
        {
            var data = new[] { new Pallet("a", 3, 4), new Pallet("Z", 3, 4), new Pallet("A", 3, 4) };
            Check(Select(Vehicle, data, 2, 8), Status.Success, 6, 8, "A", "Z");
            System.Array.Reverse(data);
            Check(Select(Vehicle, data, 2, 8), Status.Success, 6, 8, "A", "Z");
        }

        [Test]
        public void SharedFirstIdAcrossDifferentCounts()
        {
            var data = new[] { new Pallet("A", 9, 10), new Pallet("B", 4, 6),
                new Pallet("C", 2, 3), new Pallet("D", 2, 3) };
            Check(Select(Vehicle, data, 3, 16), Status.Success, 13, 16, "A", "B");
        }

        [Test]
        public void CannotReusePalletOrOverflowCapacity()
        {
            var data = new[] { new Pallet("A", int.MaxValue - 1, int.MaxValue - 1),
                new Pallet("B", 1, 1), new Pallet("C", 2, 2) };
            Check(Select(Vehicle, data, int.MaxValue, int.MaxValue), Status.Success,
                int.MaxValue, int.MaxValue, "A", "B");
            Check(Select(Vehicle, data, 3, 4), Status.Success, 3, 3, "B", "C");
        }

        [Test]
        public void VehicleVerdictPrecedesInvalidData()
        {
            Check(Select(null, null, -1, -1), Status.Unknown);
            Check(Select((CargoFit.Feature)128, null, -1, -1), Status.Unknown);
            Check(Select(CargoFit.Feature.None, null, -1, -1), Status.Incompatible);
            Check(Select(CargoFit.Feature.LooseBulk, null, -1, -1), Status.Incompatible);
            Check(Select(Vehicle, null, 1, 1), Status.InvalidInput);
        }

        [Test]
        public void InvalidDefinitionsEvenWhenTheyCannotFit()
        {
            var valid = new Pallet("A", 1, 2);
            foreach (var bad in new[] { default(Pallet), new Pallet("", 1, 2), new Pallet(" ", 1, 2),
                new Pallet("B", 0, 1), new Pallet("B", -1, 1), new Pallet("B", 2, 1),
                new Pallet("B", 1, -1), new Pallet("A", 2, 3) })
                Check(Select(Vehicle, new[] { valid, bad }, 0, 0), Status.InvalidInput);
            Check(Select(Vehicle, new[] { valid }, -1, 2), Status.InvalidInput);
            Check(Select(Vehicle, new[] { valid }, 1, -1), Status.InvalidInput);
        }

        [Test]
        public void EmptyOrInsufficientCapacity()
        {
            var data = new[] { new Pallet("A", 1, 2) };
            Check(Select(Vehicle, System.Array.Empty<Pallet>(), 1, 2), Status.NoSolution);
            Check(Select(Vehicle, data, 0, 2), Status.NoSolution);
            Check(Select(Vehicle, data, 1, 0), Status.NoSolution);
            Check(Select(Vehicle, data, 1, 1), Status.NoSolution);
        }
    }
}
