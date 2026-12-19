using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardGraftMatch;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic plot contract and bundles.
    public sealed class B8101Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;
        private static readonly (string, string)[] Allowed = { ("A", "X"), ("B", "Y") };

        [Test]
        public void CrossedPairsRejectBothInDeliveryOrder()
        {
            var result = Evaluate(P, Allowed, new[]
            {
                new Bundle("z", "A", "Y", 3), new Bundle("a", "B", "X", 7)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(0L, result.Match.MatchedPieces);
            CollectionAssert.AreEqual(new[] { "z", "a" }, result.Match.RejectedIds);
        }

        [Test]
        public void CountsPiecesAndRepeatsWithoutChangingInputs()
        {
            var pairs = new[] { ("B", "Y"), ("A", "X"), ("A", "Y") };
            var input = new[]
            {
                new Bundle("b", "B", "Y", 2), new Bundle("B", "A", "X", 3),
                new Bundle("c", "A", "Y", 5), new Bundle("d", "a", "X", 9),
                new Bundle("e", "A", "foreign", 11), new Bundle("f", "A", "X", 1)
            };
            var original = (Bundle[])input.Clone();
            var contract = ((string, string)[])pairs.Clone();
            var first = Evaluate(P | CargoFit.Feature.Refrigeration, pairs, input);
            var second = Evaluate(P | CargoFit.Feature.Refrigeration, pairs, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(11L, first.Match.MatchedPieces);
            CollectionAssert.AreEqual(new[] { "d", "e" }, first.Match.RejectedIds);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Match.MatchedPieces, second.Match.MatchedPieces);
            CollectionAssert.AreEqual(first.Match.RejectedIds, second.Match.RejectedIds);
            CollectionAssert.AreEqual(original, input);
            CollectionAssert.AreEqual(contract, pairs);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var missing = Evaluate(null, null, null);
            var unknown = Evaluate((CargoFit.Feature)9, null, null);
            var incompatible = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, missing.Status);
            Assert.IsNull(missing.Match);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Match);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Match);
        }

        [Test]
        public void EmptyLists()
        {
            var empty = Evaluate(P, Allowed, Array.Empty<Bundle>()).Match;
            Assert.AreEqual(0L, empty.MatchedPieces);
            Assert.AreEqual(0, empty.RejectedIds.Count);
            var denied = Evaluate(P, Array.Empty<(string, string)>(),
                new[] { new Bundle("z", "A", "X", 1) }).Match;
            Assert.AreEqual(0L, denied.MatchedPieces);
            CollectionAssert.AreEqual(new[] { "z" }, denied.RejectedIds);
        }

        [Test]
        public void InvalidDefinitionsAndBundles()
        {
            var b = new Bundle("z", "A", "X", 1);
            Assert.Throws<ArgumentNullException>(() => Evaluate(P, null, new[] { b }));
            Assert.Throws<ArgumentNullException>(() => Evaluate(P, Allowed, null));
            Assert.Throws<ArgumentException>(() => Evaluate(P, new[] { ("A", "X"), ("A", "X") }, new[] { b }));
            Assert.Throws<ArgumentException>(() => Evaluate(P, new[] { (" ", "X") }, new[] { b }));
            Assert.Throws<ArgumentException>(() => Evaluate(P, new[] { ("A", "") }, new[] { b }));
            Assert.Throws<ArgumentException>(() => Evaluate(P, Allowed, new[] { b, new Bundle("z", "B", "X", 2) }));
            Assert.Throws<ArgumentException>(() => Evaluate(P, Allowed, new[] { new Bundle(null, "A", "X", 1) }));
            Assert.Throws<ArgumentException>(() => Evaluate(P, Allowed, new[] { new Bundle("a", " A", "X", 1) }));
            Assert.Throws<ArgumentException>(() => Evaluate(P, Allowed, new[] { new Bundle("a", "A", " ", 1) }));
        }

        [Test]
        public void PieceBoundsAndCheckedSum()
        {
            var max = new Bundle("m", "A", "X", long.MaxValue);
            Assert.AreEqual(long.MaxValue, Evaluate(P, Allowed, new[] { max }).Match.MatchedPieces);
            Assert.Throws<OverflowException>(() => Evaluate(P, Allowed, new[] { max, new Bundle("n", "B", "Y", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(P, Allowed, new[] { new Bundle("n", "A", "X", 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(P, Allowed, new[] { new Bundle("n", "A", "Y", -1) }));
        }
    }
}
