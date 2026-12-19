using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ShuttleShuttleTubes;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament data.
    public class B9604Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly string[] halls = { "a", "Z" };
        readonly (string, long)[] classes = { ("b", 12), ("A", 6) };

        [Test]
        public void GroupsByHallAndClassInOrdinalOrder()
        {
            var result = Plan(Pallets, halls, classes, new[]
            {
                ("1", "a", "b", 7L), ("2", "Z", "b", 12L),
                ("3", "Z", "A", 8L), ("4", "a", "b", 6L)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(3, result.Lines.Count);
            CheckLine(result.Lines[0], "Z", "A", 8, 2, 4);
            CheckLine(result.Lines[1], "Z", "b", 12, 1, 0);
            CheckLine(result.Lines[2], "a", "b", 13, 2, 11);
        }

        static void CheckLine(Line line, string hall, string kind, long demand, long tubes, long surplus)
        {
            Assert.AreEqual((hall, kind, demand, tubes, surplus),
                (line.HallId, line.ClassId, line.Demand, line.Tubes, line.Surplus));
        }

        [Test]
        public void SharesOnlyWithinOneHall()
        {
            var lines = Plan(Pallets, halls, classes, new[]
            {
                ("1", "a", "b", 2L), ("2", "a", "b", 3L), ("3", "Z", "b", 7L)
            }).Lines;
            Assert.AreEqual(2, lines.Count);
            CheckLine(lines[0], "Z", "b", 7, 1, 5);
            CheckLine(lines[1], "a", "b", 5, 1, 7);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Plan(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Lines);
            var blocked = Plan(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Lines);
        }

        [Test]
        public void RejectsInvalidScenario()
        {
            var matches = new[] { ("1", "a", "b", 1L) };
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, halls, classes, null));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { "a", "a" }, classes, matches));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, halls, new[] { ("b", 0L) }, matches));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, halls, new[] { ("b", 1L), ("b", 2L) }, matches));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, halls, classes, new[] { matches[0], matches[0] }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, halls, classes, new[] { (" ", "a", "b", 1L) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, halls, classes, new[] { ("1", "A", "b", 1L) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, halls, classes, new[] { ("1", "a", "B", 1L) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, halls, classes, new[] { ("1", "a", "b", -1L) }));
        }

        [Test]
        public void HandlesLimitsWithoutWrapping()
        {
            var max = ("1", "a", "b", long.MaxValue);
            var lines = Plan(Pallets, halls, new[] { ("b", 2L) }, new[] { max }).Lines;
            CheckLine(lines[0], "a", "b", long.MaxValue, long.MaxValue / 2 + 1, 1);
            Assert.Throws<ArgumentException>(() => Plan(Pallets, halls, classes,
                new[] { max, ("2", "a", "b", 1L) }));
        }

        [Test]
        public void RepeatsWithoutReorderingInputs()
        {
            var matches = new[] { ("2", "a", "b", 0L), ("1", "Z", "A", 1L) };
            var first = Plan(Pallets, halls, classes, matches).Lines;
            var second = Plan(Pallets, halls, classes, matches).Lines;
            Assert.AreEqual(2, second.Count);
            Assert.AreEqual(first[0], second[0]);
            Assert.AreEqual(first[1], second[1]);
            CheckLine(second[1], "a", "b", 0, 0, 0);
            Assert.AreEqual(("a", "Z"), (halls[0], halls[1]));
            Assert.AreEqual((("b", 12L), ("A", 6L)), (classes[0], classes[1]));
            Assert.AreEqual((("2", "a", "b", 0L), ("1", "Z", "A", 1L)), (matches[0], matches[1]));
        }
    }
}
