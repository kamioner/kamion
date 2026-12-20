using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PaneRescueDryDock;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times are synthetic simulation minutes.
    public sealed class B7912Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Rain[] Dry = Array.Empty<Rain>();

        [Test]
        public void MergesUnsortedRainAndAllowsBothExactFinishes()
        {
            var queue = new[] { new Crate("z", 3), new Crate("A", 4), new Crate("a", 1) };
            var rain = new[] { new Rain("b", 15, 20), new Rain("c", 13, 17),
                new Rain("a", 13, 14), new Rain("d", 20, 21) };
            var plan = Plan(Pallets | CargoFit.Feature.Refrigeration, 10, 26, queue, rain);
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Verdict);
            Assert.AreEqual(3, plan.Result.Starts.Count);
            Assert.AreEqual(("z", 10L), plan.Result.Starts[0]);
            Assert.AreEqual(("A", 21L), plan.Result.Starts[1]);
            Assert.AreEqual(("a", 25L), plan.Result.Starts[2]);
            Assert.AreEqual(0, plan.Result.Remaining.Count);
            var repeat = Plan(Pallets, 10, 26, queue, rain).Result;
            CollectionAssert.AreEqual(plan.Result.Starts, repeat.Starts);
            Assert.AreEqual("b", rain[0].Id);
            Assert.AreEqual("z", queue[0].Id);
        }

        [Test]
        public void FullRainReturnsWholeQueue()
        {
            var q = new[] { new Crate("b", 2), new Crate("a", 1) };
            var result = Plan(Pallets, 5, 9, q, new[] { new Rain("r", 0, 10) }).Result;
            Assert.AreEqual(0, result.Starts.Count);
            CollectionAssert.AreEqual(q, result.Remaining);
        }

        [Test]
        public void CannotSplitOrSkipLongCrate()
        {
            var q = new[] { new Crate("x", 1), new Crate("z", 5), new Crate("a", 1) };
            var result = Plan(Pallets, 0, 10, q, new[] { new Rain("r", 5, 6) }).Result;
            Assert.AreEqual(1, result.Starts.Count);
            CollectionAssert.AreEqual(new[] { q[1], q[2] }, result.Remaining);
        }

        [Test]
        public void WaitsForFirstSufficientGapAcrossMidnight()
        {
            var result = Plan(Pallets, 1438, 1446, new[] { new Crate("x", 4) },
                new[] { new Rain("a", 0, 1438), new Rain("b", 1440, 1442),
                    new Rain("c", 1446, 1450) }).Result;
            Assert.AreEqual(("x", 1442L), result.Starts[0]);
        }

        [Test]
        public void NoWrapNearMaximum()
        {
            var q = new[] { new Crate("x", 1), new Crate("y", long.MaxValue) };
            var result = Plan(Pallets, long.MaxValue - 2, long.MaxValue, q, Dry).Result;
            Assert.AreEqual(("x", long.MaxValue - 2), result.Starts[0]);
            Assert.AreEqual("y", result.Remaining[0].Id);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Plan(null, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Result);
            var incompatible = Plan(CargoFit.Feature.None, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.IsNull(incompatible.Result);
            var invalid = Plan((CargoFit.Feature)99, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Verdict);
            Assert.IsNull(invalid.Result);
        }

        [Test]
        public void RejectsInvalidWindowAndMissingLists()
        {
            var q = Array.Empty<Crate>();
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, 0, 1, null, Dry));
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, 0, 1, q, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, -1, 1, q, Dry));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 1, 1, q, Dry));
            Assert.AreEqual(0, Plan(Pallets, 0, 1, q, Dry).Result.Starts.Count);
        }

        [Test]
        public void ValidatesEvenBlockedTail()
        {
            var first = new Crate("x", 10);
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 0, 1, new[] { first, first }, Dry));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 0, 1, new[] { new Crate(" ", 1) }, Dry));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 0, 1, new[] { first, new Crate("y", 0) }, Dry));
        }

        [Test]
        public void ValidatesRainOutsideWindow()
        {
            var q = Array.Empty<Crate>();
            var r = new Rain("r", 2, 3);
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 0, 1, q, new[] { r, r }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 0, 1, q, new[] { new Rain(null, 2, 3) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 0, 1, q, new[] { new Rain("r", 3, 2) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 0, 1, q, new[] { new Rain("r", -1, 2) }));
        }
    }
}
