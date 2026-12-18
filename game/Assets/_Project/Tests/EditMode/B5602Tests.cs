using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StandSeatRanges;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic rows and package labels.
    public class B5602Tests
    {
        static readonly Row[] Rows = { new Row("R", 8) };
        static Package P(string id, int first, int last) => new Package(id, "R", first, last);
        static Report Scan(params Package[] packages) => Check(Feature.Pallets, Rows, packages).Rows[0];

        [Test]
        public void AdjacentPackagesCoverRow()
        {
            var result = Check(Feature.Pallets | Feature.LooseBulk, Rows, new[] { P("b", 4, 8), P("a", 1, 3) });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            var row = result.Rows[0];
            Assert.AreEqual(0, row.Missing.Count + row.Overlaps.Count + row.Outside.Count);
        }

        [Test]
        public void SharedEndAndSeparateGaps()
        {
            var row = Scan(P("a", 2, 4), P("b", 4, 5), P("c", 7, 7));
            CollectionAssert.AreEqual(new[] { new Segment(4, 4) }, row.Overlaps);
            CollectionAssert.AreEqual(new[] { new Segment(1, 1), new Segment(6, 6), new Segment(8, 8) }, row.Missing);
        }

        [Test]
        public void MergeAcrossMultiplicityChanges()
        {
            var row = Scan(P("a", -4, 12), P("b", -2, 3), P("c", 2, 2), P("d", 4, 10), P("e", 13, 14));
            CollectionAssert.AreEqual(new[] { new Segment(1, 8) }, row.Overlaps);
            CollectionAssert.AreEqual(new[] { new Segment(-4, 0), new Segment(9, 14) }, row.Outside);
            Assert.AreEqual(0, row.Missing.Count);
        }

        [Test]
        public void FullIntegerDomain()
        {
            var row = Check(Feature.Pallets, new[] { new Row("R", int.MaxValue) },
                new[] { P("a", int.MinValue, int.MaxValue), P("b", int.MaxValue, int.MaxValue) }).Rows[0];
            CollectionAssert.AreEqual(new[] { new Segment(int.MinValue, 0) }, row.Outside);
            CollectionAssert.AreEqual(new[] { new Segment(int.MaxValue, int.MaxValue) }, row.Overlaps);
            Assert.AreEqual(0, row.Missing.Count);
        }

        [Test]
        public void RepeatPreservesInputAndIndependentRows()
        {
            var rows = new[] { new Row("r", 2), Rows[0] };
            var packages = new[] { P("z", 10, 11), P("Z", 13, 13) };
            var original = (Package[])packages.Clone();
            var definitions = (Row[])rows.Clone();
            for (int i = 0; i < 2; i++)
            {
                var reports = Check(Feature.Pallets, rows, packages).Rows;
                Assert.AreEqual("r", reports[0].RowId);
                CollectionAssert.AreEqual(new[] { new Segment(1, 2) }, reports[0].Missing);
                CollectionAssert.AreEqual(new[] { new Segment(1, 8) }, reports[1].Missing);
                CollectionAssert.AreEqual(new[] { new Segment(10, 11), new Segment(13, 13) }, reports[1].Outside);
                CollectionAssert.AreEqual(original, packages);
                CollectionAssert.AreEqual(definitions, rows);
            }
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            foreach (Feature? declaration in new Feature?[] { null, (Feature)9, Feature.None, Feature.Refrigeration })
            {
                var result = Check(declaration, null, null);
                Assert.AreEqual(declaration == null || declaration == (Feature)9 ? Verdict.Unknown : Verdict.Incompatible, result.Status);
                Assert.IsNull(result.Rows);
            }
        }

        [Test]
        public void RejectBadRows()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Feature.Pallets, null, null));
            Assert.Throws<ArgumentNullException>(() => Check(Feature.Pallets, Rows, null));
            foreach (var rows in new[] { Array.Empty<Row>(), new[] { Rows[0], Rows[0] },
                new[] { new Row(" ", 1) }, new[] { new Row("R", 0) }, new[] { new Row("R", -1) } })
                Assert.Throws<ArgumentException>(() => Check(Feature.Pallets, rows, Array.Empty<Package>()));
        }

        [Test]
        public void RejectBadPackages()
        {
            foreach (var bad in new[] { P(null, 1, 2), P(" ", 1, 2), P("a", 3, 4), P("b", 4, 3),
                new Package("b", null, 1, 2), new Package("b", "unknown", 1, 2) })
                Assert.Throws<ArgumentException>(() => Scan(P("a", 1, 2), bad));
        }
    }
}
