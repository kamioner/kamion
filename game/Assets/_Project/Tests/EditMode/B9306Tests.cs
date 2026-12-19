using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Counts = System.Collections.Generic.Dictionary<string, int>;
using Order = Game.Gameplay.RegattaCrewIssue.Order;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional club orders and vest counts.
    public class B9306Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void IssuesInQueueOrderAndSortsSizesOrdinally()
        {
            var stock = new Counts { ["S"] = 4, ["M"] = 2 };
            var sizes = new Counts { ["S"] = 2, ["M"] = 1 };
            var queue = new[] {
                new Order("Z", sizes), new Order("Y", new Counts { ["S"] = 3 }),
                new Order("A", new Counts { ["M"] = 1 }), new Order("B", sizes)
            };
            var (status, result) = RegattaCrewIssue.Issue(Pallets, stock, queue);
            Assert.AreEqual(CargoFit.Verdict.Compatible, status);
            CollectionAssert.AreEqual(new[] { "Z", "A" }, result.Issued.Select(x => x.ClubId));
            CollectionAssert.AreEqual(new[] { "Y", "B" }, result.Refused);
            CollectionAssert.AreEqual(new[] { "M", "S" }, result.Issued[0].Sizes.Keys);
            CollectionAssert.AreEqual(new[] { 1, 2 }, result.Issued[0].Sizes.Values);
            Assert.AreEqual(1, result.Issued[1].Sizes.Single().Value);
            Assert.AreEqual("M", result.Issued[1].Sizes.Single().Key);
            CollectionAssert.AreEqual(new[] { "M", "S" }, result.Remaining.Keys);
            CollectionAssert.AreEqual(new[] { 0, 2 }, result.Remaining.Values);
        }

        [Test]
        public void RefusalLeavesEverythingForNextClub()
        {
            var stock = new Counts { ["M"] = 2, ["S"] = 1 };
            var queue = new[] {
                new Order("A", new Counts { ["M"] = 2, ["S"] = 2 }), new Order("B", stock)
            };
            var result = RegattaCrewIssue.Issue(Pallets, stock, queue).Outcome;
            Assert.AreEqual("A", result.Refused.Single());
            Assert.AreEqual("B", result.Issued.Single().ClubId);
            CollectionAssert.AreEqual(new[] { 2, 1 }, result.Issued.Single().Sizes.Values);
            CollectionAssert.AreEqual(new[] { 0, 0 }, result.Remaining.Values);
        }

        [Test]
        public void InvalidDataEvenAfterShortage()
        {
            var stock = new Counts { ["S"] = 0 };
            var order = new Order("A", new Counts { ["S"] = 1 });
            void Reject(params Order[] queue) =>
                Assert.Throws<ArgumentException>(() => RegattaCrewIssue.Issue(Pallets, stock, queue));
            Reject(order, order);
            Reject(new Order(" ", order.Sizes));
            Reject(new Order("A", null));
            Reject(new Order("A", new Counts()));
            Reject(new Order("A", new Counts { ["S"] = 0 }));
            Reject(new Order("A", new Counts { ["S"] = -1 }));
            Reject(new Order("A", new Counts { ["S"] = 1, ["s"] = 1 }));
            Assert.Throws<ArgumentException>(() => RegattaCrewIssue.Issue(Pallets,
                new Counts { ["S"] = -1 }, new[] { order }));
            Assert.Throws<ArgumentException>(() => RegattaCrewIssue.Issue(Pallets,
                new Counts { [" "] = 1 }, new[] { order }));
            Assert.Throws<ArgumentNullException>(() => RegattaCrewIssue.Issue(Pallets, stock, null));
            Assert.Throws<ArgumentNullException>(() => RegattaCrewIssue.Issue(Pallets, null, new[] { order }));
        }

        [Test]
        public void UnknownSkipsOperation()
        {
            var result = RegattaCrewIssue.Issue(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Outcome);
        }

        [Test]
        public void IncompatibleSkipsOperation()
        {
            var result = RegattaCrewIssue.Issue(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Outcome);
        }

        [Test]
        public void RepeatableAtMaximumWithoutMutatingInputs()
        {
            var stock = new Counts { ["S"] = int.MaxValue, ["M"] = int.MaxValue };
            var sizes = new Counts(stock);
            var queue = new[] { new Order("z", sizes), new Order("Z", sizes) };
            for (int i = 0; i < 2; i++)
            {
                var result = RegattaCrewIssue.Issue(Pallets, stock, queue).Outcome;
                Assert.AreEqual("z", result.Issued.Single().ClubId);
                Assert.AreEqual("Z", result.Refused.Single());
                CollectionAssert.AreEqual(new[] { 0, 0 }, result.Remaining.Values);
                CollectionAssert.AreEqual(new[] { int.MaxValue, int.MaxValue }, stock.Values);
                CollectionAssert.AreEqual(new[] { int.MaxValue, int.MaxValue }, sizes.Values);
                Assert.AreEqual("z", queue[0].ClubId);
            }
        }
    }
}
