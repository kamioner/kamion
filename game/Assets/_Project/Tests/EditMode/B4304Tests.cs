using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StageFreightPriority;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic pallet definitions and capacities.
    public class B4304Tests
    {
        private const CargoFit.Feature Fits = CargoFit.Feature.Pallets;

        [Test]
        public void BeatsGreedyWithoutChangingInput()
        {
            var input = new[] { new Pallet("C", 3, 5), new Pallet("A", 4, 7), new Pallet("B", 3, 5) };
            var result = Select(Fits, 6, input);
            Assert.AreEqual(Status.Loaded, result.State);
            Assert.AreEqual(10L, result.Points);
            Assert.AreEqual(6, result.Slots);
            CollectionAssert.AreEqual(new[] { "B", "C" }, result.Ids);
            Assert.AreEqual("C", input[0].Id);
            Assert.AreEqual("A", input[1].Id);
        }

        [Test]
        public void FewerSlotsBeforeId()
        {
            var result = Select(Fits, 3, new[] { new Pallet("A", 3, 5), new Pallet("Z", 2, 5) });
            CollectionAssert.AreEqual(new[] { "Z" }, result.Ids);
            Assert.AreEqual(2, result.Slots);
        }

        [Test]
        public void ComparesWholeListsOrdinally()
        {
            var result = Select(Fits, 3, new[] { new Pallet("a", 2, 4), new Pallet("0", 1, 9),
                new Pallet("Z", 1, 2), new Pallet("b", 1, 2) });
            CollectionAssert.AreEqual(new[] { "0", "Z", "b" }, result.Ids);
        }

        [Test]
        public void EmptyTrip()
        {
            var result = Select(Fits, 5, new Pallet[0]);
            Assert.AreEqual(Status.Empty, result.State);
            Assert.AreEqual(0, result.Ids.Count);
            Assert.AreEqual(0L, result.Points);
            Assert.AreEqual(0, result.Slots);
            Assert.AreEqual(Status.Empty, Select(Fits, 0, new[] { new Pallet("A", 1, 3) }).State);
            Assert.AreEqual(Status.Empty, Select(Fits, 2, new[] { new Pallet("A", 1, 0) }).State);
        }

        [Test]
        public void NeverSplitsOrRepeatsPallets()
        {
            var result = Select(Fits, 4, new[] { new Pallet("A", 2, 5), new Pallet("B", 5, 99) });
            Assert.AreEqual(5L, result.Points);
            CollectionAssert.AreEqual(new[] { "A" }, result.Ids);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Select(null, -1, null).State);
            Assert.AreEqual(Status.Unknown, Select((CargoFit.Feature)99, -1, null).State);
            Assert.AreEqual(Status.Incompatible, Select(CargoFit.Feature.None, -1, null).State);
            Assert.AreEqual(Status.InvalidData, Select(Fits, 1, null).State);
            Assert.AreEqual(Status.InvalidData, Select(Fits, -1, new Pallet[0]).State);
        }

        [Test]
        public void InvalidDefinitionsEvenWhenTheyCannotFit()
        {
            foreach (var bad in new[] { default(Pallet), new Pallet("", 1, 1), new Pallet(" ", 1, 1),
                new Pallet("A", 0, 1), new Pallet("A", -1, 1), new Pallet("A", 1, -1),
                new Pallet("X", 2, 2) })
                Assert.AreEqual(Status.InvalidData, Select(Fits, 0, new[] { new Pallet("X", 1, 1), bad }).State);
        }

        [Test]
        public void OnlyFeasibleSumsCanOverflow()
        {
            var input = new[] { new Pallet("A", 1, long.MaxValue), new Pallet("a", 1, 1) };
            Assert.AreEqual(Status.InvalidData, Select(Fits, 2, input).State);
            Assert.AreEqual(long.MaxValue, Select(Fits, 1, input).Points);
            var result = Select(Fits, int.MaxValue, new[] {
                new Pallet("A", int.MaxValue, 5), new Pallet("B", 1, 1) });
            Assert.AreEqual(int.MaxValue, result.Slots);
            Assert.AreEqual(5L, result.Points);
        }
    }
}
