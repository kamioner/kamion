using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LinenBundleMix;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic orders and warehouse stock.
    public class B3704Tests
    {
        const Feature P = Feature.Pallets;

        [Test]
        public void LargestWouldLeaveAnUnfillableGap()
        {
            var stock = new[] { new Bundle("Z", 5, 1), new Bundle("A", 3, 2) };
            var r = Solve(P | Feature.Refrigeration, 6, stock);
            Assert.AreEqual(Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Exact, r.Status);
            Assert.AreEqual(2, r.Count);
            Assert.AreEqual(1, r.Picks.Count);
            Assert.AreEqual(("A", 2), r.Picks[0]);
            Assert.AreEqual("Z", stock[0].Id);
            Assert.AreEqual(2, stock[1].Stock);
        }

        [Test]
        public void CountBeforeOrdinal()
        {
            var r = Solve(P, 6, new[] { new Bundle("A", 2, 3), new Bundle("Z", 3, 2) });
            Assert.AreEqual(2, r.Count);
            Assert.AreEqual(("Z", 2), r.Picks[0]);
        }

        [Test]
        public void OrdinalTieAfterSharedPrefix()
        {
            var r = Solve(P, 13, new[] { new Bundle("a", 3, 2), new Bundle("Z", 2, 1),
                new Bundle("z", 4, 1), new Bundle("A", 7, 1) });
            Assert.AreEqual(3, r.Count);
            Assert.AreEqual(("A", 1), r.Picks[0]);
            Assert.AreEqual(("Z", 1), r.Picks[1]);
            Assert.AreEqual(("z", 1), r.Picks[2]);
        }

        [Test]
        public void NoPartialOrReusedStock()
        {
            var r = Solve(P, 6, new[] { new Bundle("A", 3, 1), new Bundle("B", 4, 1) });
            Assert.AreEqual(Outcome.Impossible, r.Status);
            Assert.AreEqual(0, r.Picks.Count);
            Assert.AreEqual(Outcome.Impossible, Solve(P, 1, new Bundle[0]).Status);
            Assert.AreEqual(Outcome.Impossible, Solve(P, 1, new[] { new Bundle("A", 1, 0) }).Status);
        }

        [Test]
        public void EmptyOrder()
        {
            var r = Solve(P, 0, new Bundle[0]);
            Assert.AreEqual(Outcome.Exact, r.Status);
            Assert.AreEqual(0, r.Count);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Solve(null, -1, null);
            var incompatible = Solve(Feature.None, -1, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.Blocked, incompatible.Status);
            Assert.AreEqual(Verdict.Unknown, Solve((Feature)8, 0, null).Fit);
        }

        [Test]
        public void InvalidDefinitionsAndOrder()
        {
            var b = new Bundle("A", 1, 1);
            Assert.AreEqual(Outcome.Invalid, Solve(P, -1, new[] { b }).Status);
            Assert.AreEqual(Outcome.Invalid, Solve(P, 1, null).Status);
            Assert.AreEqual(Outcome.Invalid, Solve(P, 1, new[] { b, new Bundle("A", 2, 0) }).Status);
            Assert.AreEqual(Outcome.Invalid, Solve(P, 0, new[] { new Bundle(" ", 1, 1) }).Status);
            Assert.AreEqual(Outcome.Invalid, Solve(P, 1, new[] { new Bundle(null, 1, 1) }).Status);
            Assert.AreEqual(Outcome.Invalid, Solve(P, 1, new[] { new Bundle("", 1, 1) }).Status);
            Assert.AreEqual(Outcome.Invalid, Solve(P, 1, new[] { new Bundle("A", 0, 1) }).Status);
            Assert.AreEqual(Outcome.Invalid, Solve(P, 1, new[] { new Bundle("A", -1, 1) }).Status);
            Assert.AreEqual(Outcome.Invalid, Solve(P, 1, new[] { new Bundle("A", 1, -1) }).Status);
        }

        [Test]
        public void ExtremeCountsStayCompressed()
        {
            const int M = int.MaxValue;
            var r = Solve(P, M, new[] { new Bundle("A", 1, M) });
            Assert.AreEqual(M, r.Count);
            Assert.AreEqual(("A", M), r.Picks[0]);
            var big = Solve(P, M, new[] { new Bundle("A", 1, M), new Bundle("B", M, M), new Bundle("C", M, M) });
            Assert.AreEqual(("B", 1), big.Picks[0]);
            var wide = Solve(P, M, new[] { new Bundle("A", M - 1, M), new Bundle("B", 1, M) });
            Assert.AreEqual(2, wide.Count);
        }
    }
}
