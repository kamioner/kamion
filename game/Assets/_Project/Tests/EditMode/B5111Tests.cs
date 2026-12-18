using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FencingSequence;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet IDs and yard limits.
    public class B5111Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(2, Status.Success, null)]
        [TestCase(1, Status.NoSolution, "B")]
        [TestCase(0, Status.NoSolution, "A")]
        [TestCase(int.MaxValue, Status.Success, null)]
        public void PeakAndFirstBlocker(int limit, Status expected, string blocker)
        {
            var stack = new[] { "A", "B", "C" };
            var order = new[] { "C", "A", "B" };
            var result = Evaluate(stack, order, limit, Pallets);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(2, result.Peak);
            Assert.AreEqual(blocker, result.FirstOverLimitId);
            CollectionAssert.AreEqual(new[] { "A", "B", "C" }, stack);
            CollectionAssert.AreEqual(new[] { "C", "A", "B" }, order);
        }

        [Test]
        public void YardPickupFreesSpaceBeforeNextUnloading()
        {
            var result = Evaluate(new[] { "A", "B", "C", "D", "E", "F", "G" },
                new[] { "C", "A", "G", "B", "F", "D", "E" }, 2, Pallets);
            Assert.AreEqual(Status.NoSolution, result.Status);
            Assert.AreEqual("E", result.FirstOverLimitId);
            Assert.AreEqual(4, result.Peak);
        }

        [Test]
        public void DirectDeliveryUsesNoSpaceAndIdsAreOrdinal()
        {
            var ids = new[] { "a", "A" };
            var result = Evaluate(ids, ids, 0, Pallets);
            Assert.AreEqual(Status.Success, result.Status);
            Assert.AreEqual(0, result.Peak);
        }

        [TestCase("A B C", "C A X", 0)]
        [TestCase("A B C", "C A A", 1)]
        [TestCase("A A", "A A", 1)]
        [TestCase("A B", "B", 1)]
        [TestCase("A", "A", -1)]
        [TestCase("A  B", "A  B", 1)]
        [TestCase(null, "A", 0)]
        [TestCase("A", null, 0)]
        public void InvalidInputHasNoPartialResult(string stack, string order, int limit)
        {
            AssertNoResult(Evaluate(stack?.Split(' '), order?.Split(' '), limit, Pallets),
                Status.InvalidData);
        }

        [Test]
        public void MissingDeclaration()
        {
            AssertNoResult(Evaluate(new[] { "A" }, new[] { "A" }, 0, null), Status.Unknown);
        }

        [Test]
        public void MissingPalletSupport()
        {
            AssertNoResult(Evaluate(new[] { "A" }, new[] { "A" }, 0, CargoFit.Feature.None),
                Status.Incompatible);
        }

        private static void AssertNoResult(Result result, Status expected)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Peak);
            Assert.IsNull(result.FirstOverLimitId);
        }
    }
}
