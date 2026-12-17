using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using R = Game.Gameplay.BulkWashGate.Result;
using Rule = Game.Gameplay.BulkWashGate.Rule;

namespace Game.Tests.EditMode
{
    public class B1805Tests
    {
        // WORKING_VALUE
        [TestCase(null, "A", "B", 10, 20, null, R.Unknown)]
        [TestCase(F.None, "A", "B", 10, 20, null, R.Incompatible)]
        [TestCase(F.LooseBulk, "A", "B", 10, 20, null, R.Required)]
        [TestCase(F.LooseBulk, "B", "A", 10, 20, null, R.NotRequired)]
        [TestCase(F.LooseBulk, "A", "C", 10, 20, null, R.MissingRule)]
        [TestCase(F.LooseBulk, "a", "B", 10, 20, null, R.MissingRule)]
        [TestCase(F.LooseBulk, "A", "B", 10, 20, 9L, R.Required)]
        [TestCase(F.LooseBulk, "A", "B", 10, 20, 10L, R.Required)]
        [TestCase(F.LooseBulk, "A", "B", 10, 20, 11L, R.Washed)]
        [TestCase(F.LooseBulk, "A", "B", 10, 20, 20L, R.Required)]
        [TestCase(F.LooseBulk, "A", "B", 10, 20, 21L, R.Required)]
        [TestCase(F.LooseBulk, "A", "B", 10, 20, -1L, R.InvalidInput)]
        [TestCase(F.LooseBulk, "A", "B", 10, long.MaxValue, long.MaxValue - 1, R.Washed)]
        [TestCase(F.LooseBulk, "A", "B", 21, 20, null, R.InvalidInput)]
        [TestCase(F.LooseBulk, " ", "B", 10, 20, null, R.InvalidInput)]
        public void ChecksTransition(F? declared, string from, string to, long unload,
            long inspection, long? wash, R expected)
        {
            var rules = new[] { new Rule("A", "B", true), new Rule("B", "A", false) };
            var history = wash.HasValue ? new[] { wash.Value } : Array.Empty<long>();
            Assert.AreEqual(expected, BulkWashGate.Check(declared, from, to, unload, inspection, history, rules));
        }

        [Test]
        public void ChecksFitBeforeContext()
        {
            Assert.AreEqual(R.Unknown, BulkWashGate.Check(null, null, null, -1, -1, null, null));
            Assert.AreEqual(R.Incompatible, BulkWashGate.Check(F.None, null, null, -1, -1, null, null));
        }

        [Test]
        public void PreservesHistoryAndRejectsConflictingRules()
        {
            var history = new long[] { 21, 11, 9 };
            var rule = new Rule("A", "B", true);
            Assert.AreEqual(R.Washed, BulkWashGate.Check(F.LooseBulk, "A", "B", 10, 20, history, new[] { rule }));
            CollectionAssert.AreEqual(new long[] { 21, 11, 9 }, history);
            Assert.AreEqual(R.InvalidInput, BulkWashGate.Check(F.LooseBulk, "A", "B", 10, 20,
                history, new[] { rule, new Rule("A", "B", false) }));
        }
    }
}
