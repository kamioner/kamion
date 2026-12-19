using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrienteerStakes;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All example dimensions are WORKING_VALUE, in mm.
    public class B8004Tests
    {
        [Test]
        public void ExactFitAndDamagedLongerStake()
        {
            var points = new[] { new Point("low", 700), new Point("high", 900), new Point("mid", 800) };
            var stakes = new[] { new Stake("long", 950, false), new Stake("broken", 1000, true),
                new Stake("exact", 900, false), new Stake("short", 699, false) };
            var result = Assign(Feature.Pallets | Feature.Refrigeration, points, stakes);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(new[] { ("high", "exact"), ("mid", "long") }, result.Result.Pairs);
            Assert.AreEqual(new[] { "low" }, result.Result.Unassigned);
            Assert.IsFalse(result.Result.Complete);
        }

        [Test]
        public void NewlyEligibleShorterStakeTakesPriority()
        {
            var plan = Assign(Feature.Pallets, new[] { new Point("a", 1), new Point("b", 2) },
                new[] { new Stake("A", 3, false), new Stake("B", 2, false), new Stake("C", 1, false) }).Result;
            Assert.IsTrue(plan.Complete);
            Assert.AreEqual(new[] { ("b", "B"), ("a", "C") }, plan.Pairs);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutMutatingInputs()
        {
            var points = new[] { new Point("a", 9), new Point("Z", 9), new Point("A", 9) };
            var stakes = new[] { new Stake("x", 10, false), new Stake("Y", 10, false) };
            var beforePoints = (Point[])points.Clone();
            var beforeStakes = (Stake[])stakes.Clone();
            var first = Assign(Feature.Pallets, points, stakes).Result;
            var again = Assign(Feature.Pallets, points, stakes).Result;
            Assert.AreEqual(beforePoints, points);
            Assert.AreEqual(beforeStakes, stakes);
            Assert.AreEqual(new[] { ("A", "Y"), ("Z", "x") }, first.Pairs);
            Assert.AreEqual(new[] { "a" }, first.Unassigned);
            Assert.AreEqual(first.Pairs, again.Pairs);
            Assert.AreEqual(first.Unassigned, again.Unassigned);
        }

        [Test]
        public void MaximumAndMinimumPositiveLengths()
        {
            var plan = Assign(Feature.Pallets, new[] { new Point("p", int.MaxValue), new Point("q", 1) },
                new[] { new Stake("s", int.MaxValue, false), new Stake("t", 1, false) }).Result;
            Assert.AreEqual(new[] { ("p", "s"), ("q", "t") }, plan.Pairs);
        }

        [Test]
        public void EmptyStockStillReportsAllPoints()
        {
            var plan = Assign(Feature.Pallets, new[] { new Point("a", 1), new Point("b", 2) },
                Array.Empty<Stake>()).Result;
            Assert.IsEmpty(plan.Pairs);
            Assert.AreEqual(new[] { "b", "a" }, plan.Unassigned);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Assign(null, null, null);
            var flags = Assign((Feature)8 | Feature.Pallets, null, null);
            var blocked = Assign(Feature.None, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(Verdict.Unknown, flags.Status);
            Assert.IsNull(flags.Result);
            Assert.AreEqual(Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void InvalidDefinitionsIncludeDamagedStock()
        {
            var points = new[] { new Point("p", 1) };
            var stakes = new[] { new Stake("s", 1, true) };
            const Feature ok = Feature.Pallets;
            Assert.Throws<ArgumentNullException>(() => Assign(ok, null, stakes));
            Assert.Throws<ArgumentNullException>(() => Assign(ok, points, null));
            Assert.Throws<ArgumentException>(() => Assign(ok, new[] { default(Point) }, stakes));
            Assert.Throws<ArgumentException>(() => Assign(ok, points, new[] { new Stake(" ", 1, true) }));
            Assert.Throws<ArgumentException>(() => Assign(ok, new[] { points[0], new Point("p", 2) }, stakes));
            Assert.Throws<ArgumentException>(() => Assign(ok, points, new[] { stakes[0], new Stake("s", 2, false) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(ok, new[] { new Point("p", 0) }, stakes));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(ok, points, new[] { new Stake("s", int.MinValue, true) }));
        }
    }
}
