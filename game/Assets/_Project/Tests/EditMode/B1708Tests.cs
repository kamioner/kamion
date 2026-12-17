using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using static Game.Gameplay.ChillExcursionRuns;

namespace Game.Tests.EditMode
{
    public class B1708Tests
    {
        const F Cold = F.Refrigeration;

        [Test]
        public void DeclarationGatesMeasurements()
        {
            foreach (F? declared in new F?[] { null, F.None })
            {
                var expected = declared.HasValue ? V.Incompatible : V.Unknown;
                var result = Analyze(declared, 20, 50, new[] { (0L, 2L, 19) });
                Assert.AreEqual(expected, result.Status);
                Assert.IsEmpty(result.Runs);
                Assert.IsNull(result.Longest);
                Assert.AreEqual(expected, Analyze(declared, 50, 20, null).Status);
            }
        }

        [Test]
        public void SideGapAndBandEdgesSplitRunsAndFirstWinsTie()
        {
            var input = new (long, long, int)[] {
                (8,12,51), (2,4,18), (0,2,19), (4,8,52), (13,21,55),
                (21,22,50), (22,23,51), (23,24,20), (24,25,19)
            };
            var copy = input.Clone();
            var result = Analyze(Cold, 20, 50, input);
            Assert.AreEqual(copy, input);
            Assert.AreEqual(V.Compatible, result.Status);
            var expected = new (Side, long, long)[] {
                (Side.Below,0,4), (Side.Above,4,12), (Side.Above,13,21),
                (Side.Above,22,23), (Side.Below,24,25)
            };
            Assert.AreEqual(expected.Length, result.Runs.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                var run = result.Runs[i];
                Assert.AreEqual(expected[i], (run.Direction, run.From, run.To));
            }
            Assert.AreEqual(result.Runs[1], result.Longest.Value);
            Assert.AreEqual(8L, result.Longest.Value.DurationSeconds);
        }

        [Test]
        public void EmptyAndInBandHaveNoLongest()
        {
            Assert.IsNull(Analyze(Cold, 0, 0, Array.Empty<(long,long,int)>()).Longest);
            Assert.IsNull(Analyze(Cold, 0, 0, new[] { (0L,1L,0) }).Longest);
        }

        [Test]
        public void MergedDurationFitsAtTimeLimit()
        {
            var result = Analyze(Cold, int.MinValue, 0,
                new[] { (0L,1L,1), (1L,long.MaxValue,int.MaxValue) });
            Assert.AreEqual(long.MaxValue, result.Longest.Value.DurationSeconds);
        }

        [Test]
        public void RejectsInvalidBandMissingSamplesAndOverlapEvenInBand()
        {
            Assert.Throws<ArgumentNullException>(() => Analyze(Cold, 0, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Analyze(Cold, 1, 0, Array.Empty<(long,long,int)>()));
            Assert.Throws<ArgumentException>(() =>
                Analyze(Cold, 0, 0, new[] { (0L,2L,0), (1L,3L,1) }));
        }

        [TestCase(-1L, 1L)]
        [TestCase(2L, 2L)]
        [TestCase(3L, 1L)]
        public void RejectsInvalidTime(long from, long to)
        {
            Assert.Throws<ArgumentException>(() => Analyze(Cold, 0, 0, new[] { (from,to,0) }));
        }
    }
}
