using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BalloonMeetDeck;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic team IDs and deck layouts.
    public class B7308Tests
    {
        [Test]
        public void InterleavedAndIndependentRows()
        {
            var rows = new[] { new[] { "B", "A", "B", "A", "C" }, Array.Empty<string>(),
                new[] { "C" }, new[] { "a", "A", "A" } };
            var result = Plan(Feature.Pallets, "A", rows);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            var b = result.Blockers;
            Assert.AreEqual(3, b.Count);
            Assert.AreEqual((0, 0, "B"), (b[0].Row, b[0].Depth, b[0].TeamId));
            Assert.AreEqual((0, 2, "B"), (b[1].Row, b[1].Depth, b[1].TeamId));
            Assert.AreEqual((3, 0, "a"), (b[2].Row, b[2].Depth, b[2].TeamId));
        }

        [Test]
        public void NoMoves()
        {
            Assert.AreEqual(0, Plan(Feature.Pallets, "A", Array.Empty<string[]>()).Blockers.Count);
            Assert.AreEqual(0, Plan(Feature.Pallets, "A", new[] { Array.Empty<string>() }).Blockers.Count);
            Assert.AreEqual(0, Plan(Feature.Pallets, "A", new[] { new[] { "B" } }).Blockers.Count);
            Assert.AreEqual(0, Plan(Feature.Pallets, "A", new[] { new[] { "A", "B" } }).Blockers.Count);
        }

        [Test]
        public void CargoGate()
        {
            var rows = new[] { new[] { "B", "A" } };
            var unknown = Plan(null, "A", rows);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Blockers);
            var invalidFlags = Plan((Feature)8, "A", rows);
            Assert.AreEqual(Verdict.Unknown, invalidFlags.Status);
            Assert.IsNull(invalidFlags.Blockers);
            var rejected = Plan(Feature.None, "A", rows);
            Assert.AreEqual(Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Blockers);
            Assert.AreEqual(1, Plan(Feature.Pallets | Feature.Refrigeration, "A", rows).Blockers.Count);
        }

        [Test]
        public void InvalidInputsIncludingTail()
        {
            const Feature f = Feature.Pallets;
            Assert.Throws<ArgumentNullException>(() => Plan(f, "A", null));
            Assert.Throws<ArgumentException>(() => Plan(f, "A", new string[][] { null }));
            Assert.Throws<ArgumentException>(() => Plan(f, null, Array.Empty<string[]>()));
            Assert.Throws<ArgumentException>(() => Plan(f, " A", Array.Empty<string[]>()));
            Assert.Throws<ArgumentException>(() => Plan(f, "A", new[] { new[] { "A", " " } }));
            Assert.Throws<ArgumentException>(() => Plan(f, "A", new[] { new string[] { null } }));
        }

        [Test]
        public void RepeatableSnapshot()
        {
            var rows = new[] { new[] { "Z", "B", "A" } };
            var first = Plan(Feature.Pallets, "A", rows).Blockers;
            var second = Plan(Feature.Pallets, "A", rows).Blockers;
            Assert.AreEqual("Z,B,A", string.Join(",", rows[0]));
            Assert.AreEqual(2, first.Count);
            Assert.AreEqual(first.Count, second.Count);
            Assert.AreEqual(first[0], second[0]);
            Assert.AreEqual(first[1], second[1]);
            rows[0][0] = "X";
            Assert.AreEqual("Z", first[0].TeamId);
        }
    }
}
