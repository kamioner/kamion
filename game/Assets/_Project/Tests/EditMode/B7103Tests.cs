using System;
using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: each character represents one motif ID.
    public class B7103Tests
    {
        private static string[] Ids(string text) =>
            Array.ConvertAll(text.ToCharArray(), c => c.ToString());

        [TestCase("ABC", "ABC", 0, 3)]
        [TestCase("ABAC", "ACABA", 2, 5)]
        [TestCase("ABC", "CABCABCA", 2, 8)]
        [TestCase("ABAB", "BAB", 1, 3)]
        [TestCase("A", "AAAA", 0, 4)]
        [TestCase("ABAC", "ACABB", 2, 4)]
        [TestCase("ABAD", "AC", 0, 1)]
        [TestCase("ABC", "a", 0, 0)]
        [TestCase("AAAB", "AAB", 1, 3)]
        public void ComparesInOrder(string cycle, string order, int offset, int prefix)
        {
            var pattern = Ids(cycle);
            var delivery = Ids(order);
            for (int run = 0; run < 2; run++)
            {
                var check = KilnTileFrieze.Check(Feature.Pallets | Feature.Refrigeration, pattern, delivery);
                Assert.AreEqual(Verdict.Compatible, check.Status);
                Assert.IsTrue(check.Comparison.HasValue);
                var result = check.Comparison.Value;
                Assert.AreEqual(offset, result.Offset);
                Assert.AreEqual(prefix, result.PrefixLength);
                Assert.AreEqual(prefix == order.Length, result.Matches);
                Assert.AreEqual(prefix == order.Length ? (int?)null : prefix, result.MismatchIndex);
                CollectionAssert.AreEqual(Ids(cycle), pattern);
                CollectionAssert.AreEqual(Ids(order), delivery);
            }
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)128, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void ChecksPalletsFirst(Feature? declared, Verdict expected)
        {
            var check = KilnTileFrieze.Check(declared, null, null);
            Assert.AreEqual(expected, check.Status);
            Assert.IsFalse(check.Comparison.HasValue);
        }

        [Test]
        public void RejectsMissingLists()
        {
            Assert.Throws<ArgumentNullException>(() => KilnTileFrieze.Check(Feature.Pallets, null, Ids("A")));
            Assert.Throws<ArgumentNullException>(() => KilnTileFrieze.Check(Feature.Pallets, Ids("A"), null));
        }

        [Test]
        public void RejectsEmptyListsAndInvalidIdsEvenAfterMismatch()
        {
            foreach (var invalid in new[] { Ids(""), Ids("X "), new[] { "X", null }, new[] { "" } })
            {
                Assert.Throws<ArgumentException>(() => KilnTileFrieze.Check(Feature.Pallets, invalid, Ids("A")));
                Assert.Throws<ArgumentException>(() => KilnTileFrieze.Check(Feature.Pallets, Ids("A"), invalid));
            }
        }
    }
}
