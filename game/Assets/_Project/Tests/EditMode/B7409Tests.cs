using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BookRelayBranchSwap;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs and slot counts are synthetic.
    public class B7409Tests
    {
        private static readonly Crate[] Full = { new Crate("x", "Z", 2), new Crate("X", "A", 1) };
        private static readonly Crate[] Empty = Array.Empty<Crate>();
        private static readonly string[] None = Array.Empty<string>();

        [Test]
        public void FullSwapIsRepeatable()
        {
            var ids = new[] { "x" };
            var returns = new[] { new Crate("r", "Z", 2) };
            var stops = new[] { new Stop("Z", ids, returns), new Stop("A", new[] { "X" }, Empty) };
            var first = Evaluate(F.Pallets | F.LooseBulk, 3, Full, stops);
            Assert.AreEqual(V.Compatible, first.Status);
            var result = first.Operation.Value;
            Assert.IsTrue(result.Feasible);
            Assert.AreEqual(3L, result.PeakSlots);
            Assert.AreEqual(2L, result.FinalSlots);
            Assert.IsNull(result.FirstOverflowStop);
            Assert.AreEqual(result, Evaluate(F.Pallets, 3, Full, stops).Operation.Value);
            Assert.AreEqual("x", Full[0].Id);
            Assert.AreEqual("Z", stops[0].BranchId);
            Assert.AreEqual("x", ids[0]);
            Assert.AreEqual("r", returns[0].Id);
        }

        [Test]
        public void RepeatCannotFreeSlotsTwice()
        {
            var issue = new[] { "x" };
            var result = Evaluate(F.Pallets, 3, Full, new[] {
                new Stop("Z", issue, Empty),
                new Stop("Z", issue, new[] { new Crate("r", "Z", 3) })
            }).Operation.Value;
            Assert.IsFalse(result.Feasible);
            Assert.AreEqual(Failure.AlreadyIssued, result.FirstFailure);
            Assert.AreEqual(1, result.FirstRepeatStop);
            Assert.AreEqual(1, result.FirstOverflowStop);
            Assert.AreEqual(4L, result.FinalSlots);
        }

        [Test]
        public void FirstOverflowPrecedesPeak()
        {
            var result = Evaluate(F.Pallets, 3, Full, new[] {
                new Stop("Z", None, new[] { new Crate("r", "Z", 1) }),
                new Stop("A", None, new[] { new Crate("s", "A", 2) }),
                new Stop("Z", new[] { "x" }, Empty)
            }).Operation.Value;
            Assert.AreEqual(Failure.Capacity, result.FirstFailure);
            Assert.AreEqual(0, result.FirstOverflowStop);
            Assert.AreEqual(6L, result.PeakSlots);
            Assert.AreEqual(4L, result.FinalSlots);
        }

        [Test]
        public void DepartureCounts()
        {
            var result = Evaluate(F.Pallets, 2, Full, Array.Empty<Stop>()).Operation.Value;
            Assert.AreEqual(-1, result.FirstOverflowStop);
            Assert.AreEqual(3L, result.PeakSlots);
            Assert.IsFalse(result.Feasible);
            Assert.AreEqual(0L, Evaluate(F.Pallets, 1, Empty, Array.Empty<Stop>()).Operation.Value.PeakSlots);
        }

        [Test]
        public void GatePrecedesManifest()
        {
            foreach (F? feature in new F?[] { null, (F)128, F.None, F.Refrigeration })
            {
                var response = Evaluate(feature, 0, null, null);
                Assert.AreEqual(feature == F.None || feature == F.Refrigeration ? V.Incompatible : V.Unknown, response.Status);
                Assert.IsNull(response.Operation);
            }
        }

        [Test]
        public void RejectsBadManifest()
        {
            var route = Array.Empty<Stop>();
            Assert.Throws<ArgumentNullException>(() => Evaluate(F.Pallets, 1, null, route));
            Assert.Throws<ArgumentNullException>(() => Evaluate(F.Pallets, 1, Full, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(F.Pallets, 0, Full, route));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(F.Pallets, 1, new[] { new Crate("q", "A", -1) }, route));
            Assert.Throws<ArgumentException>(() => Evaluate(F.Pallets, 3, new[] { Full[0], Full[0] }, route));
            Assert.Throws<ArgumentException>(() => Evaluate(F.Pallets, 3, new[] { new Crate(" ", "A", 1) }, route));
            foreach (var bad in new[] {
                new Stop(null, None, Empty), new Stop("Z", null, Empty), new Stop("Z", None, null),
                new Stop("Z", new[] { "missing" }, Empty), new Stop("Z", new[] { "X" }, Empty),
                new Stop("Z", new[] { "x" }, new[] { Full[0] }),
                new Stop("Z", None, new[] { new Crate("r", "A", 1) })
            })
                Assert.Throws<ArgumentException>(() => Evaluate(F.Pallets, 3, Full, new[] { bad }));
        }

        [Test]
        public void CheckedSlotArithmetic()
        {
            var max = new[] { new Crate("m", "A", long.MaxValue) };
            var pickup = new[] { new Crate("r", "A", 1) };
            Assert.Throws<OverflowException>(() => Evaluate(F.Pallets, long.MaxValue, new[] { max[0], pickup[0] }, Array.Empty<Stop>()));
            Assert.Throws<OverflowException>(() => Evaluate(F.Pallets, long.MaxValue, max, new[] { new Stop("A", None, pickup) }));
            Assert.IsTrue(Evaluate(F.Pallets, long.MaxValue, max, new[] { new Stop("A", new[] { "m" }, pickup) }).Operation.Value.Feasible);
        }
    }
}
