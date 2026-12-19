using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BookRelaySerials;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic annual collections.
    public class B7402Tests
    {
        static readonly (string, Interval)[] Titles = { ("a", new Interval(2, 8)), ("Z", new Interval(3, 3)) };
        static readonly (string, int)[] Empty = Array.Empty<(string, int)>();

        [Test]
        public void BothEndsAndInteriorAreMissing()
        {
            var scans = new[] { ("a", 6), ("Z", 3), ("a", 3), ("a", 6), ("Z", 3), ("a", 6) };
            var original = scans.Clone();
            var result = Check(F.Pallets | F.Refrigeration, Titles, scans);
            Assert.AreEqual(V.Compatible, result.Verdict);
            var data = result.Data;
            Assert.AreEqual("Z", data.Titles[0].TitleId);
            Assert.IsEmpty(data.Titles[0].Gaps);
            Assert.AreEqual("a", data.Titles[1].TitleId);
            CollectionAssert.AreEqual(new[] { new Interval(2, 2), new Interval(4, 5), new Interval(7, 8) },
                data.Titles[1].Gaps);
            CollectionAssert.AreEqual(new[] { ("a", 6), ("Z", 3), ("a", 6) }, data.Duplicates);
            var again = Check(F.Pallets, Titles, scans).Data;
            CollectionAssert.AreEqual(data.Duplicates, again.Duplicates);
            CollectionAssert.AreEqual(data.Titles[1].Gaps, again.Titles[1].Gaps);
            CollectionAssert.AreEqual((Array)original, scans);
            Assert.AreEqual("a", Titles[0].Item1);
        }

        [Test]
        public void NoScansMeansWholeRanges()
        {
            var data = Check(F.Pallets, Titles, Empty).Data;
            Assert.IsEmpty(data.Duplicates);
            Assert.AreEqual(new Interval(3, 3), data.Titles[0].Gaps[0]);
            Assert.AreEqual(new Interval(2, 8), data.Titles[1].Gaps[0]);
        }

        [Test]
        public void MaximumIssueDoesNotWrap()
        {
            var data = Check(F.Pallets, new[] { ("A", new Interval(1, int.MaxValue)) },
                new[] { ("A", int.MaxValue), ("A", 1) }).Data;
            CollectionAssert.AreEqual(new[] { new Interval(2, int.MaxValue - 1) }, data.Titles[0].Gaps);
        }

        [TestCase(-1, V.Unknown)]
        [TestCase(8, V.Unknown)]
        [TestCase(0, V.Incompatible)]
        [TestCase(2, V.Incompatible)]
        public void BlockedBeforeReadingManifest(int flags, V expected)
        {
            var result = Check(flags == -1 ? (F?)null : (F)flags, null, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.IsNull(result.Data);
        }

        [TestCase(null, 1, 2)]
        [TestCase(" ", 1, 2)]
        [TestCase(" a", 1, 2)]
        [TestCase("a", 0, 2)]
        [TestCase("a", 3, 2)]
        public void BadDefinition(string id, int first, int last)
        {
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, new[] { (id, new Interval(first, last)) }, Empty));
        }

        [TestCase(null, 3)]
        [TestCase("A", 3)]
        [TestCase("a", 1)]
        [TestCase("a", 9)]
        public void BadScan(string id, int number)
        {
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, Titles, new[] { (id, number) }));
        }

        [Test]
        public void MissingOrRepeatedDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Check(F.Pallets, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Check(F.Pallets, Titles, null));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, Array.Empty<(string, Interval)>(), Empty));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, new[] { Titles[0], Titles[0] }, Empty));
        }
    }
}
