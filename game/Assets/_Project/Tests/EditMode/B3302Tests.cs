using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LibraryBranchLoan;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic quantities for one title.
    public sealed class B3302Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void LargestFirstThenOrdinalAndPartialLastPickup()
        {
            var input = new[] { ("a", 9L, 3L, 2L), ("Z", 5L, 0L, 1L), ("C", 8L, 1L, 1L) };
            var original = input.Clone();
            var result = Plan(Pallets, "T", 9, input);
            Assert.AreEqual(Outcome.Fulfilled, result.Status);
            Assert.AreEqual(new[] { ("C", 6L), ("Z", 3L) }, result.Pickups);
            Assert.AreEqual(0L, result.Shortage);
            Assert.AreEqual(original, input);
        }

        [Test]
        public void BelowMinimumDoesNotReduceAnotherSurplus()
        {
            var result = Plan(Pallets, "T", 7, new[] { ("A", 1L, 10L, 0L), ("B", 8L, 2L, 1L) });
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Assert.AreEqual(new[] { ("B", 5L) }, result.Pickups);
            Assert.AreEqual(2L, result.Shortage);
        }

        [Test]
        public void EmptyNetworkHasNoSolution()
        {
            var result = Plan(Pallets, "T", 3, System.Array.Empty<(string, long, long, long)>());
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Assert.AreEqual(0, result.Pickups.Count);
            Assert.AreEqual(3L, result.Shortage);
        }

        [Test]
        public void ZeroRequestNeedsNoPickup()
        {
            var result = Plan(Pallets, "T", 0, new[] { ("A", 1L, 0L, 0L) });
            Assert.AreEqual(Outcome.Fulfilled, result.Status);
            Assert.AreEqual(0, result.Pickups.Count);
            Assert.AreEqual(0L, result.Shortage);
        }

        [Test]
        public void ExtremeReservesAndSurplusesDoNotOverflow()
        {
            const long max = long.MaxValue;
            var result = Plan(Pallets, "T", max, new[] {
                ("A", 0L, max, max), ("B", max - 1, 0L, 0L), ("C", max - 2, 0L, 0L) });
            Assert.AreEqual(Outcome.Fulfilled, result.Status);
            Assert.AreEqual(new[] { ("B", max - 1), ("C", 1L) }, result.Pickups);
            Assert.AreEqual(0L, result.Shortage);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Plan(null, null, -1, null);
            var incompatible = Plan(CargoFit.Feature.None, null, -1, null);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.AreEqual(0, unknown.Pickups.Count);
            Assert.AreEqual(null, unknown.Shortage);
            Assert.AreEqual(Outcome.Incompatible, incompatible.Status);
            Assert.AreEqual(0, incompatible.Pickups.Count);
            Assert.AreEqual(null, incompatible.Shortage);
        }

        [Test]
        public void InvalidRequest()
        {
            var input = new[] { ("A", 1L, 0L, 0L) };
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "", 1, input).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "T", -1, input).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "T", 1, null).Status);
        }

        [TestCase(" ", 1, 0, 0)]
        [TestCase(null, 1, 0, 0)]
        [TestCase("A", 1, 0, 0)]
        [TestCase("B", -1, 0, 0)]
        [TestCase("B", 1, -1, 0)]
        [TestCase("B", 1, 0, -1)]
        public void InvalidLaterBranchRejectsWholePlan(string id, int stock, int minimum, int blocked)
        {
            var result = Plan(Pallets, "T", 1, new[] { ("A", 2L, 0L, 0L), (id, (long)stock, (long)minimum, (long)blocked) });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.Pickups.Count);
            Assert.AreEqual(null, result.Shortage);
        }
    }
}
