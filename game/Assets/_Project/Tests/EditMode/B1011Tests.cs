using System.Collections.Generic;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1011Tests
    {
        // WORKING_VALUE: synthetic offers, route, ramps and observations.
        static IReadOnlyList<RampWithdrawal> Compare(bool? first, bool? last)
        {
            var previous = new BackhaulIndex(new[] { ("A","D","B",true), ("B","D","B",true), ("C","D","B",true) });
            var current = new BackhaulIndex(new[] { ("C","D","B",true) });
            var ramps = new Dictionary<string, string> { ["B"]="R2", ["A"]="R1", ["C"]="R1" };
            var before = new Dictionary<string, bool> { ["R2"]=true };
            var after = new Dictionary<string, bool> { ["R2"]=true };
            if (first.HasValue) before.Add("R1", first.Value);
            if (last.HasValue) after.Add("R1", last.Value);
            return RampWithdrawal.ChangesSince(current, previous, "D", "B", ramps, before, after);
        }

        [Test]
        public void OnlyOneWithdrawalCoincidesWithClosure()
        {
            var rows = Compare(true, false);
            CollectionAssert.AreEqual(new[] { "A", "B" }, rows.Select(r => r.OfferId));
            CollectionAssert.AreEqual(new[] { "R1", "R2" }, rows.Select(r => r.RampId));
            Assert.That(rows[0].CoincidesWithClosure, Is.True);
            Assert.That(rows[1].CoincidesWithClosure, Is.False);
        }

        [TestCase(null, false, null)]
        [TestCase(true, null, null)]
        [TestCase(false, false, false)]
        [TestCase(false, true, false)]
        public void RequiresObservedTransition(bool? before, bool? after, bool? expected)
        {
            var row = Compare(before, after)[0];
            Assert.That(row.WasOpen, Is.EqualTo(before));
            Assert.That(row.IsOpen, Is.EqualTo(after));
            Assert.That(row.CoincidesWithClosure, Is.EqualTo(expected));
        }
    }
}
