using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BowlingRackDeposit;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample IDs and amounts in grosze.
    public class B6715Tests
    {
        private const Feature Pallets = Feature.Pallets;
        private static readonly Issue[] Empty = Array.Empty<Issue>();
        private static Movement Give(string id, long rate) => new Movement(id, ActionKind.Issue, rate);
        private static Movement Take(string id, long rate = 0) => new Movement(id, ActionKind.Return, rate);

        [Test]
        public void HistoricalRateAndReissue()
        {
            var start = new[] { new Issue("Z", 1200), new Issue("A", 500) };
            var events = new[] { Take("Z", 1800), Give("Z", 1800), Take("A"), Take("Z"), Give("A", 700) };
            var outcome = Check(Pallets | Feature.LooseBulk, start, events);
            Assert.AreEqual(Verdict.Compatible, outcome.Status);
            Assert.AreEqual(Failure.None, outcome.Failure);
            var result = outcome.Result;
            Assert.AreEqual(3500L, result.RefundGr);
            Assert.AreEqual(700L, result.OpenBalanceGr);
            Assert.AreEqual(3, result.Returns.Count);
            Assert.AreEqual(start[0], result.Returns[0]);
            Assert.AreEqual(start[1], result.Returns[1]);
            Assert.AreEqual(new Issue("Z", 1800), result.Returns[2]);
            Assert.AreEqual(1, result.Open.Count);
            Assert.AreEqual(new Issue("A", 700), result.Open[0]);
        }

        [Test]
        public void OrdinalRepeatableWithoutInputChanges()
        {
            var start = new[] { new Issue("a", 0), new Issue("Z", 1) };
            var events = new[] { Give("A", 2), Take("Z") };
            var first = Check(Pallets, start, events).Result;
            var second = Check(Pallets, start, events).Result;
            Assert.AreEqual(new Issue("a", 0), start[0]);
            Assert.AreEqual(new Issue("Z", 1), start[1]);
            Assert.AreEqual(Give("A", 2), events[0]);
            Assert.AreEqual(Take("Z"), events[1]);
            Assert.AreEqual(new Issue("A", 2), first.Open[0]);
            Assert.AreEqual(start[0], first.Open[1]);
            Assert.AreEqual(first.Open, second.Open);
            Assert.AreEqual(first.Returns, second.Returns);
            Assert.AreEqual(first.RefundGr, second.RefundGr);
            Assert.AreEqual(first.OpenBalanceGr, second.OpenBalanceGr);
            var next = Check(Pallets, first.Open, new[] { Take("A"), Take("a") }).Result;
            Assert.AreEqual(2L, next.RefundGr);
            Assert.AreEqual(0, next.Open.Count);
        }

        [Test]
        public void MissingIssueAndRepeatedReturn()
        {
            var missing = Check(Pallets, Empty, new[] { Take("A"), Give("A", 1) });
            Assert.AreEqual(Failure.NotIssued, missing.Failure);
            Assert.IsNull(missing.Result);
            var repeated = Check(Pallets, Empty, new[] { Give("A", 1), Take("A"), Take("A") });
            Assert.AreEqual(Failure.NotIssued, repeated.Failure);
            Assert.IsNull(repeated.Result);
        }

        [Test]
        public void CannotOverwriteOpenIssue()
        {
            var outcome = Check(Pallets, Empty, new[] { Give("A", 1), Give("A", 2) });
            Assert.AreEqual(Failure.AlreadyIssued, outcome.Failure);
            Assert.IsNull(outcome.Result);
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            var events = new[] { Take("A") };
            var unknown = Check(null, Empty, events);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(Failure.None, unknown.Failure);
            var badFlags = Check((Feature)8, Empty, events);
            Assert.AreEqual(Verdict.Unknown, badFlags.Status);
            Assert.IsNull(badFlags.Result);
            var incompatible = Check(Feature.Refrigeration, Empty, events);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
            Assert.AreEqual(Failure.None, incompatible.Failure);
        }

        [Test]
        public void InvalidDefinitionsAndEvents()
        {
            var none = Array.Empty<Movement>();
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, none));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, Empty, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { new Issue("A", 1), new Issue("A", 2) }, none));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new Issue[1], none));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Empty, new[] { Take(" ") }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, new[] { new Issue("A", -1) }, none));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, Empty, new[] { Give("A", -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, Empty, new[] { Take("A", -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, Empty, new[] { new Movement("A", (ActionKind)99) }));
        }

        [Test]
        public void AmountLimits()
        {
            var start = new[] { new Issue("A", long.MaxValue) };
            var result = Check(Pallets, start, new[] { Take("A") }).Result;
            Assert.AreEqual(long.MaxValue, result.RefundGr);
            Assert.AreEqual(0L, result.OpenBalanceGr);
            Assert.Throws<OverflowException>(() => Check(Pallets, new[] { start[0], new Issue("B", 1) }, Array.Empty<Movement>()));
            Assert.Throws<OverflowException>(() => Check(Pallets, start, new[] { Give("B", 1) }));
            Assert.Throws<OverflowException>(() => Check(Pallets, start, new[] { Take("A"), Give("A", 1), Take("A") }));
        }
    }
}
