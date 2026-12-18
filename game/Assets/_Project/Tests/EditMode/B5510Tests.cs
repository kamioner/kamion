using NUnit.Framework;
using static Game.Gameplay.GlassArtFace;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    public sealed class B5510Tests
    {
        // WORKING_VALUE: sample declarations and orientations.
        [TestCase(Side.Front, Direction.West, Direction.North, 1)]
        [TestCase(Side.Front, Direction.North, Direction.West, 3)]
        [TestCase(Side.Back, Direction.South, Direction.North, 2)]
        [TestCase(Side.Back, Direction.East, Direction.East, 0)]
        public void SameSide(Side side, Direction actual, Direction design, int expected)
        {
            var result = Check(Feature.Pallets | Feature.Refrigeration, side, actual, side, design);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(expected == 0 ? Outcome.Aligned : Outcome.Rotate, result.Status);
            Assert.AreEqual(expected, result.ClockwiseQuarterTurns);
        }

        [TestCase(Side.Front, Direction.East, Side.Back, Direction.East, Outcome.OppositeSide)]
        [TestCase(Side.Back, Direction.West, Side.Front, Direction.North, Outcome.OppositeSide)]
        [TestCase(Side.Front, Direction.Unknown, Side.Back, Direction.North, Outcome.InvalidData)]
        [TestCase(Side.Back, Direction.South, Side.Back, (Direction)int.MaxValue, Outcome.InvalidData)]
        [TestCase(Side.Front, (Direction)int.MinValue, Side.Front, Direction.East, Outcome.InvalidData)]
        [TestCase(Side.Unknown, Direction.North, Side.Front, Direction.North, Outcome.InvalidData)]
        [TestCase(Side.Back, Direction.North, (Side)99, Direction.North, Outcome.InvalidData)]
        public void NoRotation(Side actual, Direction top, Side design, Direction target, Outcome expected)
        {
            var result = Check(Feature.Pallets, actual, top, design, target);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.ClockwiseQuarterTurns);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)9, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void CargoFirst(Feature? declared, Verdict expected)
        {
            var result = Check(declared, Side.Front, Direction.Unknown, Side.Back, Direction.North);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.ClockwiseQuarterTurns);
        }

        [Test]
        public void Repeatable()
        {
            var first = Check(Feature.Pallets, Side.Front, Direction.West, Side.Front, Direction.North);
            Check(Feature.None, Side.Back, Direction.East, Side.Front, Direction.West);
            Assert.AreEqual(first, Check(Feature.Pallets, Side.Front, Direction.West, Side.Front, Direction.North));
        }
    }
}
