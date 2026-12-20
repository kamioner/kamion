using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DartsTipShaftPairs;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament inventory.
    public class B11102Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void AggregatesLotsAndKeepsShortagesSeparate()
        {
            var tips = new[] { new Lot("g3", "a", 30, 2), new Lot("g2", "Z", 30, 3),
                new Lot("g1", "Z", 30, 2) };
            var shafts = new[] { new Lot("s1", "a", 30, 3), new Lot("s2", "Z", 30, 4) };
            var result = Match(Pallets, tips, shafts);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Paired, result.Status);
            Assert.AreEqual(6L, result.Value.PairCount);
            Assert.AreEqual(2, result.Value.Classes.Count);
            Assert.AreEqual(("Z", 30, 4L, 1L, 0L), result.Value.Classes[0]);
            Assert.AreEqual(("a", 30, 2L, 0L, 1L), result.Value.Classes[1]);
        }

        [Test]
        public void SameThreadOneMillimetreApartLeavesBothLots()
        {
            var result = Match(Pallets, new[] { new Lot("g", "A", 31, 1) },
                new[] { new Lot("s", "A", 30, 1) });
            Assert.AreEqual(Outcome.NoPairs, result.Status);
            Assert.AreEqual(0L, result.Value.PairCount);
            Assert.AreEqual(2, result.Value.Classes.Count);
            Assert.AreEqual(("A", 30, 0L, 0L, 1L), result.Value.Classes[0]);
            Assert.AreEqual(("A", 31, 0L, 1L, 0L), result.Value.Classes[1]);
        }

        [Test]
        public void ChecksPalletsBeforeInventory()
        {
            var unknown = Match(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsNull(unknown.Value);
            var rejected = Match(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Verdict);
            Assert.AreEqual(Outcome.Blocked, rejected.Status);
            Assert.IsNull(rejected.Value);
        }

        private static void Invalid(Lot[] tips, Lot[] shafts)
        {
            var result = Match(Pallets, tips, shafts);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Value);
        }

        [Test]
        public void RejectsMalformedAndDuplicateLots()
        {
            var valid = new[] { new Lot("s", "A", 30, 1) };
            Invalid(null, valid);
            Invalid(valid, valid);
            Invalid(new[] { new Lot(" ", "A", 30, 1) }, valid);
            Invalid(new[] { new Lot("g", null, 30, 1) }, valid);
            Invalid(new[] { new Lot("g", "A", 0, 1) }, valid);
            Invalid(valid, new[] { new Lot("g", "A", 30, -1) });
        }

        [Test]
        public void ChecksBothClassAndTotalOverflow()
        {
            var g = new Lot("g", "A", 30, long.MaxValue);
            var s = new Lot("s", "A", 30, long.MaxValue);
            Assert.AreEqual(long.MaxValue, Match(Pallets, new[] { g }, new[] { s }).Value.PairCount);
            Invalid(new[] { g, new Lot("x", "A", 30, 1) }, new[] { s });
            Invalid(new[] { g, new Lot("x", "B", 30, 1) },
                new[] { s, new Lot("y", "B", 30, 1) });
        }

        [Test]
        public void RepeatAndPermutationPreserveRowsAndInput()
        {
            var b = new Lot("b", "B", 30, 3);
            var a = new Lot("a", "A", 30, 1);
            var tips = new[] { b, a };
            var shafts = new[] { new Lot("s", "A", 30, 1) };
            var first = Match(Pallets, tips, shafts).Value;
            var repeat = Match(Pallets, tips, shafts).Value;
            var reversed = Match(Pallets, new[] { a, b }, shafts).Value;
            Assert.AreEqual(first.PairCount, repeat.PairCount);
            Assert.AreEqual(first.Classes, repeat.Classes);
            Assert.AreEqual(first.Classes, reversed.Classes);
            Assert.AreEqual(new[] { b, a }, tips);
            Assert.AreEqual(new[] { new Lot("s", "A", 30, 1) }, shafts);
        }
    }
}
