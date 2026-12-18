using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.NewsprintReturns;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B4013Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Package[] Empty = Array.Empty<Package>();

        [Test]
        public void TwoIssuesAtOneKiosk()
        {
            var deliveries = new[] { new Package("a", "K", "2", 5),
                new Package("b", "K", "10", 6), new Package("c", "K", "10", 4) };
            var returns = new[] { new Package("r", "K", "2", 3),
                new Package("s", "K", "10", 4), new Package("t", "K", "2", 3),
                new Package("u", "K", "10", 2) };
            var result = Check(Pallets, deliveries, returns);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var groups = result.Groups;
            Assert.AreEqual(2, groups.Count);
            Assert.AreEqual("10", groups[0].IssueId);
            Assert.AreEqual(Decision.Settled, groups[0].Status);
            Assert.AreEqual(10L, groups[0].Delivered);
            Assert.AreEqual(6L, groups[0].Accepted);
            Assert.AreEqual(4L, groups[0].Remaining);
            Assert.AreEqual(Decision.Excess, groups[1].Status);
            Assert.AreEqual(6L, groups[1].Returned);
            Assert.AreEqual(0L, groups[1].Accepted);
            Assert.IsNull(groups[1].Remaining);
            Assert.AreEqual("a", deliveries[0].Id);
            Assert.AreEqual("r", returns[0].Id);
        }

        [Test]
        public void UnknownPairsAndUntouchedStock()
        {
            var groups = Check(Pallets, new[] { new Package("a", "K", "1", 7) },
                new[] { new Package("b", "k", "1", 2), new Package("c", "K", "01", 3),
                    new Package("d", "k", "1", 4) }).Groups;
            Assert.AreEqual(3, groups.Count);
            Assert.AreEqual(Decision.UnknownPair, groups[0].Status);
            Assert.AreEqual(0L, groups[0].Accepted);
            Assert.IsNull(groups[0].Remaining);
            Assert.AreEqual(7L, groups[1].Remaining);
            Assert.AreEqual("k", groups[2].PointId);
            Assert.AreEqual(Decision.UnknownPair, groups[2].Status);
            Assert.AreEqual(6L, groups[2].Returned);
        }

        [Test]
        public void ExactReturnAtLimit()
        {
            var batch = new[] { new Package("a", "K", "1", long.MaxValue) };
            var group = Check(Pallets, batch, batch).Groups[0];
            Assert.AreEqual(long.MaxValue, group.Accepted);
            Assert.AreEqual(0L, group.Remaining);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Check(null, null, null);
            var incompatible = Check(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.AreEqual(0, unknown.Groups.Count);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.AreEqual(0, incompatible.Groups.Count);
        }

        [Test]
        public void InvalidData()
        {
            var item = new Package("a", "K", "1", 1);
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, Empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { item, item }, Empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Empty, new[] { item, item }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { new Package("", "K", "1", 1) }, Empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { new Package("a", " ", "1", 1) }, Empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Empty, new[] { new Package("a", "K", null, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, new[] { new Package("a", "K", "1", 0) }, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, Empty, new[] { new Package("a", "K", "1", -1) }));
            var overflow = new[] { item, new Package("b", "K", "1", long.MaxValue) };
            Assert.Throws<OverflowException>(() => Check(Pallets, overflow, Empty));
            Assert.Throws<OverflowException>(() => Check(Pallets, Empty, overflow));
        }
    }
}
