using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ReceiptRecountVote;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B2008Tests
    {
        private static Result Check(params Vote[] votes) =>
            Evaluate(F.Pallets, 10, new (string, IReadOnlyList<Vote>)[] { ("P", votes) }).Items[0];

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Evaluate(null, -1, null);
            var incompatible = Evaluate(F.None, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsEmpty(unknown.Items);
            Assert.IsEmpty(incompatible.Items);
        }

        [Test]
        public void TwoIndependentCounts()
        {
            var first = new Vote("A", 7);
            Assert.AreEqual(Decision.NeedSecond, Check(first).Status);
            var agreement = Check(first, new Vote("B", 7));
            Assert.AreEqual(Decision.Agreement, agreement.Status);
            Assert.AreEqual(7L, agreement.AcceptedCount);
            var split = Check(first, new Vote("B", 9));
            Assert.AreEqual(Decision.NeedThird, split.Status);
            Assert.IsNull(split.AcceptedCount);
            var duplicate = Check(first, first);
            Assert.AreEqual(Decision.DuplicateController, duplicate.Status);
            Assert.IsNull(duplicate.AcceptedCount);
        }

        [TestCase("C", 7, Decision.Majority)]
        [TestCase("C", 9, Decision.Majority)]
        [TestCase("C", 8, Decision.Disputed)]
        [TestCase("A", 9, Decision.DuplicateController)]
        public void ThirdCount(string controller, int count, Decision expected)
        {
            var result = Check(new Vote("A", 7), new Vote("B", 9), new Vote(controller, count));
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(expected == Decision.Majority ? (long?)count : null, result.AcceptedCount);
        }

        [Test]
        public void OrdinalIdsAndLimits()
        {
            var items = new (string Id, IReadOnlyList<Vote> Votes)[] {
                ("a", new[] { new Vote("A", 0), new Vote("a", 0) }),
                ("Z", new[] { new Vote("A", long.MaxValue), new Vote("B", long.MaxValue) })
            };
            var result = Evaluate(F.Pallets, long.MaxValue, items);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual("Z", result.Items[0].ItemId);
            Assert.AreEqual(long.MaxValue, result.Items[0].AcceptedCount);
            Assert.AreEqual(0L, result.Items[1].AcceptedCount);
            Assert.AreEqual("a", items[0].Id);
        }

        [Test]
        public void InvalidInput()
        {
            Assert.Throws<ArgumentException>(() => Check());
            Assert.Throws<ArgumentException>(() => Check(default(Vote)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Vote("A", -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Vote("A", 11)));
            Assert.Throws<ArgumentNullException>(() => Evaluate(F.Pallets, 10, null));
        }
    }
}
