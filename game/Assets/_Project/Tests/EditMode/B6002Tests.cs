using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BilliardRailPairs;
using static Game.Gameplay.BilliardRailPairs.Side;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public sealed class B6002Tests
    {
        // WORKING_VALUE: synthetic profiles, IDs and lengths in mm.
        [Test]
        public void OrdinalChoiceAndManifestOrderAreRepeatable()
        {
            var input = new[] {
                new Rail("r2", Right, "A", 900), new Rail("z", Left, "B", 900),
                new Rail("a", Left, "A", 900), new Rail("Z", Left, "A", 900),
                new Rail("r1", Right, "A", 900), new Rail("b", Left, "A", 900)
            };
            var before = (Rail[])input.Clone();
            for (int pass = 0; pass < 2; pass++)
            {
                var result = Match(input, Pallets | Refrigeration);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
                Assert.AreEqual(2, result.Pairs.Count);
                Assert.AreEqual("a", result.Pairs[0].Left.Id);
                Assert.AreEqual("r2", result.Pairs[0].Right.Id);
                Assert.AreEqual("Z", result.Pairs[1].Left.Id);
                Assert.AreEqual("r1", result.Pairs[1].Right.Id);
                Assert.AreEqual(2, result.Remaining.Count);
                Assert.AreEqual("z", result.Remaining[0].Id);
                Assert.AreEqual("b", result.Remaining[1].Id);
                for (int i = 0; i < input.Length; i++)
                    Assert.AreEqual(before[i], input[i]);
            }
        }

        [Test]
        public void EqualSideCountsCannotCompensateForDifferentProfilesOrLengths()
        {
            var input = new[] {
                new Rail("1", Left, "A", 900), new Rail("2", Right, "a", 900),
                new Rail("3", Left, "B", 900), new Rail("4", Right, "B", 901)
            };
            var result = Match(input, Pallets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.Pairs.Count);
            Assert.AreEqual(4, result.Remaining.Count);
            for (int i = 0; i < input.Length; i++)
                Assert.AreEqual(input[i], result.Remaining[i]);
        }

        [Test]
        public void FullLengthRangeNeedsNoArithmetic()
        {
            var result = Match(new[] {
                new Rail("L", Left, "A", int.MaxValue), new Rail("R", Right, "A", int.MaxValue),
                new Rail("S", Right, "A", 1)
            }, Pallets);
            Assert.AreEqual(1, result.Pairs.Count);
            Assert.AreEqual("R", result.Pairs[0].Right.Id);
            Assert.AreEqual(1, result.Remaining.Count);
            Assert.AreEqual("S", result.Remaining[0].Id);
            Assert.AreEqual(0, Match(Array.Empty<Rail>(), Pallets).Pairs.Count);
        }

        [Test]
        public void InvalidManifestIsRejected()
        {
            var left = new Rail("L", Left, "A", 900);
            Assert.Throws<ArgumentNullException>(() => Match(null, Pallets));
            Assert.Throws<ArgumentException>(() => Match(new[] { left, new Rail("L", Right, "B", 1) }, Pallets));
            Assert.Throws<ArgumentException>(() => Match(new[] { new Rail(" ", Left, "A", 1) }, Pallets));
            Assert.Throws<ArgumentException>(() => Match(new[] { new Rail("X", Left, null, 1) }, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(new[] { new Rail("X", (Side)9, "A", 1) }, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(new[] { new Rail("X", Left, "A", 0) }, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(new[] { new Rail("X", Left, "A", -1) }, Pallets));
        }

        [Test]
        public void BlockedCoursesSkipTheManifest()
        {
            CheckBlocked(null, CargoFit.Verdict.Unknown);
            CheckBlocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            CheckBlocked(None, CargoFit.Verdict.Incompatible);
            CheckBlocked(LooseBulk, CargoFit.Verdict.Incompatible);
        }

        private static void CheckBlocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Match(null, declared);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(0, result.Pairs.Count);
            Assert.AreEqual(0, result.Remaining.Count);
        }
    }
}
