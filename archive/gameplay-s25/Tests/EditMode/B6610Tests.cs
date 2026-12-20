using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Show = Game.Gameplay.DomeShows.Show;

namespace Game.Tests
{
    // All example minutes and IDs are WORKING_VALUE.
    public class B6610Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TwoShortShowsBeatOneLongAcrossMidnight()
        {
            var input = new[] { new Show("long", 1430, 1470), new Show("a", 1450, 1470),
                new Show("early", 1429, 1431), new Show("z", 1430, 1445) };
            var plan = DomeShows.Plan(Pallets | CargoFit.Feature.Refrigeration, 1430, 1475, 5, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Status);
            Assert.AreEqual(new[] { "z", "a" }, plan.Selected.Select(s => s.Id).ToArray());
            Assert.AreEqual(new[] { "long", "a", "early", "z" }, input.Select(s => s.Id).ToArray());
        }

        [Test]
        public void EqualFinishUsesOrdinalRegardlessOfInputOrder()
        {
            var input = new[] { new Show("a", 0, 8), new Show("Z", 2, 8) };
            Assert.AreEqual("Z", DomeShows.Plan(Pallets, 0, 8, 0, input).Selected.Single().Id);
            Assert.AreEqual("Z", DomeShows.Plan(Pallets, 0, 8, 0, input.Reverse()).Selected.Single().Id);
        }

        [Test]
        public void BreakRequiredBetweenShowsAndBeforeTeardown()
        {
            var input = new[] { new Show("x", 0, 4), new Show("y", 5, 7), new Show("z", 6, 9) };
            Assert.AreEqual(new[] { "x", "z" }, DomeShows.Plan(Pallets, 0, 11, 2, input).Selected.Select(s => s.Id).ToArray());
            Assert.AreEqual("x", DomeShows.Plan(Pallets, 0, 10, 2, input).Selected.Single().Id);
            Assert.AreEqual(0, DomeShows.Plan(Pallets, 0, 5, 2, input).Selected.Count);
        }

        [Test]
        public void ZeroBreakAllowsTouchingShows()
        {
            var input = new[] { new Show("x", 0, 1), new Show("y", 1, 2) };
            Assert.AreEqual(2, DomeShows.Plan(Pallets, 0, 2, 0, input).Selected.Count);
            Assert.AreEqual(0, DomeShows.Plan(Pallets, 1, 1, 0, input).Selected.Count);
        }

        [Test]
        public void NoWraparoundAtLastMinute()
        {
            const long end = long.MaxValue;
            var input = new[] { new Show("last", end - 2, end - 1) };
            Assert.AreEqual(1, DomeShows.Plan(Pallets, 0, end, 1, input).Selected.Count);
            Assert.AreEqual(0, DomeShows.Plan(Pallets, 0, end, 2, input).Selected.Count);
        }

        [Test]
        public void CargoBlocksOperation()
        {
            var input = new[] { new Show("x", 0, 1) };
            var unknown = DomeShows.Plan(null, 0, 1, 0, input);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Selected);
            var missing = DomeShows.Plan(CargoFit.Feature.None, 0, 1, 0, input);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Selected);
        }

        [Test]
        public void InvalidDefinitionsEvenOutsideWindow()
        {
            void Check(params Show[] input) => DomeShows.Plan(Pallets, 0, 1, 0, input);
            Assert.Throws<ArgumentNullException>(() => Check(null));
            Assert.Throws<ArgumentException>(() => Check(default(Show)));
            Assert.Throws<ArgumentException>(() => Check(new Show(" ", 0, 1)));
            Assert.Throws<ArgumentException>(() => Check(new Show("x", 0, 1), new Show("x", 2, 3)));
            Assert.Throws<ArgumentException>(() => Check(new Show("x", -1, 1)));
            Assert.Throws<ArgumentException>(() => Check(new Show("x", 2, 2)));
            Assert.Throws<ArgumentException>(() => Check(new Show("x", 3, 2)));
        }

        [Test]
        public void InvalidPlanningRange()
        {
            var empty = Array.Empty<Show>();
            Assert.Throws<ArgumentOutOfRangeException>(() => DomeShows.Plan(Pallets, -1, 1, 0, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => DomeShows.Plan(Pallets, 2, 1, 0, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => DomeShows.Plan(Pallets, 0, 1, -1, empty));
            Assert.AreEqual(0, DomeShows.Plan(Pallets, 0, 1, 0, empty).Selected.Count);
        }
    }
}
