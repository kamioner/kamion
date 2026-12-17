using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GritSplitBay;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B3412Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void LargestWrongKindSkippedAndInputUnchanged()
        {
            var bays = new[] { ("a", "salt", 3L), ("x", "sand", 20L), ("b", "salt", 8L) };
            var original = bays.Clone();
            var result = Plan(Bulk, "salt", 10, bays);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(new[] { ("b", 8L), ("a", 2L) }, result.Drops);
            Assert.AreEqual(0L, result.RemainingKg);
            Assert.AreEqual(original, bays);
        }

        [Test]
        public void ExactFillStopsAfterOrdinalWinner()
        {
            var result = Plan(Bulk, "salt", 5, new[] { ("a", "salt", 5L), ("Z", "salt", 5L) });
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(new[] { ("Z", 5L) }, result.Drops);
            Assert.AreEqual(0L, result.RemainingKg);
        }

        [Test]
        public void PartialKeepsRemainder()
        {
            var result = Plan(Bulk, "salt", 9, new[] { ("a", "salt", 4L), ("b", "salt", 0L) });
            Assert.AreEqual(Outcome.Partial, result.Status);
            Assert.AreEqual(new[] { ("a", 4L) }, result.Drops);
            Assert.AreEqual(5L, result.RemainingKg);
        }

        [Test]
        public void NoMatchingSpace()
        {
            var result = Plan(Bulk, "salt", 9, new[] { ("x", "sand", 10L) });
            Assert.AreEqual(Outcome.NoSpace, result.Status);
            Assert.AreEqual(0, result.Drops.Count);
            Assert.AreEqual(9L, result.RemainingKg);
        }

        [Test]
        public void InvalidDataRejectedEvenAfterSufficientBay()
        {
            var first = ("a", "salt", 5L);
            Assert.AreEqual(Outcome.InvalidInput, Plan(Bulk, "salt", 1, new[] { first, first }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(Bulk, "salt", 1, new[] { first, ("b", "sand", -1L) }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(Bulk, "salt", -1, new[] { first }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(Bulk, " ", 1, new[] { first }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(Bulk, "salt", 1, new[] { ("", "salt", 1L) }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(Bulk, "salt", 1, null).Status);
        }

        [Test]
        public void UnknownDeclaration() => CheckBlocked(null, Outcome.Unknown);

        [Test]
        public void UnknownFlag() => CheckBlocked((CargoFit.Feature)128, Outcome.Unknown);

        [Test]
        public void ExplicitlyIncompatible() => CheckBlocked(CargoFit.Feature.None, Outcome.Incompatible);

        private static void CheckBlocked(CargoFit.Feature? declared, Outcome expected)
        {
            var result = Plan(declared, "salt", 2, new[] { ("a", "salt", 3L) });
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(0, result.Drops.Count);
            Assert.AreEqual(2L, result.RemainingKg);
        }

        [Test]
        public void CapacitySumMayExceedLong()
        {
            var result = Plan(Bulk, "salt", long.MaxValue,
                new[] { ("a", "salt", 2L), ("b", "salt", long.MaxValue - 1) });
            Assert.AreEqual(new[] { ("b", long.MaxValue - 1), ("a", 1L) }, result.Drops);
            Assert.AreEqual(0L, result.RemainingKg);
        }

        [Test]
        public void EmptyLoadNeedsNoBay()
        {
            var result = Plan(Bulk, "salt", 0, new[] { ("a", "salt", 3L) });
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(0, result.Drops.Count);
        }
    }
}
