using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PipeShockReview;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public sealed class B5410Tests
    {
        private static readonly Rule[] Rules = { new Rule("A", 5, 2, 2) };

        [Test]
        public void InterleavedAcrossMidnight()
        {
            var rules = new[] { new Rule("b", 9, 1, 0), Rules[0], new Rule("a", 0, 1, 0) };
            var samples = new[] {
                new Sample("A", 1438, 99), new Sample("A", 1439, 6),
                new Sample("b", 1440, 9), new Sample("A", 1441, 7),
                new Sample("A", 1442, 8), new Sample("A", 1443, 5),
                new Sample("A", 1444, 10), new Sample("A", 1445, 11),
                new Sample("a", 1446, 12)
            };
            var original = samples.ToArray();
            var ids = rules.ToArray();
            for (int pass = 0; pass < 2; pass++)
            {
                var result = Review(Pallets | Refrigeration, 1439, 1446, rules, samples);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.AreEqual("A,a,b", string.Join(",", result.Report.Keys));
                var a = result.Report["A"].Value;
                Assert.AreEqual(11, a.PeakG);
                Assert.AreEqual(2, a.SeriesCount);
                Assert.AreEqual(3, a.LongestSeries);
                Assert.AreEqual(1441L, a.FirstReachedMinute);
                Assert.IsNull(result.Report["a"]);
                var b = result.Report["b"].Value;
                Assert.AreEqual(9, b.PeakG);
                Assert.AreEqual(0, b.SeriesCount);
                Assert.IsNull(b.FirstReachedMinute);
                Assert.IsTrue(original.SequenceEqual(samples));
                Assert.IsTrue(ids.SequenceEqual(rules));
            }
        }

        [Test]
        public void LongGapRestartsAndEqualMinutesKeepOrder()
        {
            var samples = new[] {
                new Sample("A", 0, 6), new Sample("A", 3, 7),
                new Sample("A", 3, 4), new Sample("A", 3, 8), new Sample("A", 5, 9)
            };
            var a = Review(Pallets, 0, 6, Rules, samples).Report["A"].Value;
            Assert.AreEqual(3, a.SeriesCount);
            Assert.AreEqual(2, a.LongestSeries);
            Assert.AreEqual(5L, a.FirstReachedMinute);
        }

        [Test]
        public void ZeroGapAndExtremeValues()
        {
            var rules = new[] { new Rule("A", 0, 1, 0), new Rule("B", 0, int.MaxValue, long.MaxValue) };
            var samples = new[] {
                new Sample("B", 0, 1), new Sample("B", long.MaxValue - 1, 1),
                new Sample("A", long.MaxValue - 1, int.MaxValue), new Sample("A", long.MaxValue - 1, 1)
            };
            var report = Review(Pallets, 0, long.MaxValue, rules, samples).Report;
            Assert.AreEqual(int.MaxValue, report["A"].Value.PeakG);
            Assert.AreEqual(long.MaxValue - 1, report["A"].Value.FirstReachedMinute);
            Assert.AreEqual(2, report["A"].Value.LongestSeries);
            Assert.AreEqual(2, report["B"].Value.LongestSeries);
            Assert.IsNull(report["B"].Value.FirstReachedMinute);
        }

        [Test]
        public void EmptyLogHasNoAssessment()
        {
            Assert.IsNull(Review(Pallets, 0, 1, Rules, Array.Empty<Sample>()).Report["A"]);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, None, LooseBulk })
            {
                var result = Review(declared, -1, 0, null, null);
                Assert.AreEqual(declared == None || declared == LooseBulk
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, result.Fit);
                Assert.IsNull(result.Report);
            }
        }

        [Test]
        public void RejectsInvalidDefinitionsAndWindows()
        {
            var empty = Array.Empty<Sample>();
            Assert.Throws<ArgumentNullException>(() => Review(Pallets, 0, 1, null, empty));
            Assert.Throws<ArgumentNullException>(() => Review(Pallets, 0, 1, Rules, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Review(Pallets, -1, 1, Rules, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Review(Pallets, 1, 1, Rules, empty));
            Assert.Throws<ArgumentException>(() => Review(Pallets, 0, 1, Array.Empty<Rule>(), empty));
            foreach (var rule in new[] { Rules[0], default(Rule), new Rule(" ", 1, 1, 1),
                new Rule("B", -1, 1, 1), new Rule("B", 1, 0, 1), new Rule("B", 1, 1, -1) })
                Assert.Throws<ArgumentException>(() => Review(Pallets, 0, 1, new[] { Rules[0], rule }, empty));
        }

        [Test]
        public void RejectsInvalidLog()
        {
            foreach (var sample in new[] { default(Sample), new Sample("B", 1, 1),
                new Sample("A", -1, 1), new Sample("A", 1, -1), new Sample("A", 0, 1) })
                Assert.Throws<ArgumentException>(() => Review(Pallets, 0, 2, Rules,
                    new[] { new Sample("A", 1, 1), sample }));
        }
    }
}
