using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrchardPressBins;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B3801Tests
    {
        private const CargoFit.Feature Vehicle = CargoFit.Feature.Pallets;

        [Test]
        public void ExactMultipleAndOneKgOver()
        {
            var input = new[] { new Orchard("b", 301, 1), new Orchard("A", 300, 1) };
            var result = Plan(Vehicle, input, 100, 5);
            Assert.AreEqual(Status.Ready, result.State);
            Assert.AreEqual(5, result.TotalBins);
            Assert.AreEqual(0, result.MissingBins);
            Assert.AreEqual(2, result.Needs.Count);
            Assert.AreEqual("A", result.Needs[0].Id);
            Assert.AreEqual(2, result.Needs[0].AdditionalBins);
            Assert.AreEqual(3, result.Needs[1].AdditionalBins);
            Assert.AreEqual("b", input[0].Id);
        }

        [Test]
        public void RoundEachOrchardBeforeUsingWarehouse()
        {
            var input = new[] { new Orchard("a", 1, 0), new Orchard("Z", 1, 0),
                new Orchard("z", 0, 9) };
            var result = Plan(Vehicle | CargoFit.Feature.Refrigeration, input, 100, 1);
            Assert.AreEqual(Status.Shortage, result.State);
            Assert.AreEqual(2, result.TotalBins);
            Assert.AreEqual(1, result.MissingBins);
            Assert.AreEqual("Z", result.Needs[0].Id);
            Assert.AreEqual(0, result.Needs[2].AdditionalBins);
        }

        [Test]
        public void VehicleCheckedFirst()
        {
            Assert.AreEqual(Status.Unknown, Plan(null, null, 0, -1).State);
            Assert.AreEqual(Status.Unknown, Plan((CargoFit.Feature)8, null, 0, -1).State);
            Assert.AreEqual(Status.Incompatible, Plan(CargoFit.Feature.None, null, 0, -1).State);
            Assert.AreEqual(Status.InvalidData, Plan(Vehicle, null, 0, -1).State);
        }

        [Test]
        public void InvalidDefinitionsAndRanges()
        {
            var row = new Orchard("A", 100, 0);
            Assert.AreEqual(Status.InvalidData, Plan(Vehicle, null, 1, 0).State);
            Assert.AreEqual(Status.InvalidData, Plan(Vehicle, new[] { row }, 0, 0).State);
            Assert.AreEqual(Status.InvalidData, Plan(Vehicle, new[] { row }, 1, -1).State);
            Assert.AreEqual(Status.InvalidData, Plan(Vehicle, new[] { row, row }, 1, 0).State);
            foreach (var bad in new[] { default(Orchard), new Orchard("", 0, 0),
                new Orchard(" ", 0, 0), new Orchard("B", -1, 0), new Orchard("B", 0, -1) })
            {
                var result = Plan(Vehicle, new[] { row, bad }, 1, 0);
                Assert.AreEqual(Status.InvalidData, result.State);
                Assert.AreEqual(0, result.Needs.Count);
            }
        }

        [Test]
        public void LargeCapacityAndTotalOverflow()
        {
            const int max = int.MaxValue;
            var full = new Orchard("A", max, 0);
            var covered = new Orchard("B", max, max);
            Assert.AreEqual(0, Plan(Vehicle, new[] { covered }, max, 0).TotalBins);
            Assert.AreEqual(max, Plan(Vehicle, new[] { full }, 1, 0).MissingBins);
            var result = Plan(Vehicle, new[] { full, new Orchard("B", 1, 0) }, 1, max);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.AreEqual(0, result.TotalBins);
        }
    }
}
