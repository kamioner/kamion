using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlazePanelPairs;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic warehouse labels.
    public class B5903Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MatchesOnceInOrdinalOrder()
        {
            var input = new[]
            {
                new Carton("L2", "A", "1", Side.Left),
                new Carton("r", "A", "1", Side.Right),
                new Carton("L10", "A", "1", Side.Left),
                new Carton("R", "A", "1", Side.Right),
                new Carton("L3", "A", "1", Side.Left),
                new Carton("B", "B", "1", Side.Right),
                new Carton("C", "A", "2", Side.Right),
                new Carton("D", "B", "2", Side.Right),
                new Carton("E", "B", "2", Side.Left)
            };
            var original = (Carton[])input.Clone();
            var run = Match(Pallets | CargoFit.Feature.Refrigeration, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            Assert.AreEqual(new[] { ("E", "D"), ("L10", "R"), ("L2", "r") }, run.Value.Pairs);
            Assert.AreEqual(new[] { "B", "C", "L3" }, run.Value.OrphanIds);
            Assert.AreEqual(original, input);
            Array.Reverse(input);
            var repeat = Match(Pallets, input).Value;
            Assert.AreEqual(run.Value.Pairs, repeat.Pairs);
            Assert.AreEqual(run.Value.OrphanIds, repeat.OrphanIds);
        }

        [Test]
        public void EmptyAndUnmatchedAreValid()
        {
            var empty = Match(Pallets, Array.Empty<Carton>()).Value;
            Assert.IsEmpty(empty.Pairs);
            Assert.IsEmpty(empty.OrphanIds);
            var result = Match(Pallets, new[] {
                new Carton("1", "a", "X", Side.Left),
                new Carton("2", "A", "X", Side.Right)
            }).Value;
            Assert.IsEmpty(result.Pairs);
            Assert.AreEqual(new[] { "1", "2" }, result.OrphanIds);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(9, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void GatesBeforeValidation(int? flags, CargoFit.Verdict expected)
        {
            var run = Match((CargoFit.Feature?)flags, null);
            Assert.AreEqual(expected, run.Status);
            Assert.IsNull(run.Value);
        }

        [TestCase(null, "A", "1")]
        [TestCase(" ", "A", "1")]
        [TestCase("L", "", "1")]
        [TestCase("L", "A", null)]
        public void MissingId(string id, string motif, string shade)
        {
            Assert.Throws<ArgumentException>(() => Match(Pallets,
                new[] { new Carton(id, motif, shade, Side.Left) }));
        }

        [Test]
        public void InvalidManifest()
        {
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(Pallets,
                new[] { new Carton("L", "A", "1", (Side)int.MaxValue) }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] {
                new Carton("L", "A", "1", Side.Left),
                new Carton("L", "B", "2", Side.Right)
            }));
        }
    }
}
