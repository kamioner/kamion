using System;
using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Link = Game.Gameplay.BerryTrace.Link;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional trip and complaint IDs.
    public class B6812Tests
    {
        const Feature Ready = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void MixedPalletStopsAtFirstNeighbours()
        {
            var links = new[]
            {
                new Link("F", "n", "3"), new Link("F", "other", "3"),
                new Link("F", "n", "2"), new Link("G", "A", "2"),
                new Link("G", "B", "2"), new Link("G", "A", "10"),
                new Link("G", "A", "10"), new Link("F", "n", "10"),
                new Link("F", "Z", "10")
            };
            var reported = new[] { "B", "A", "A", "a", "X", "X" };
            var original = (Link[])links.Clone();
            var first = BerryTrace.Check(Ready | Feature.LooseBulk, links, reported);
            Assert.AreEqual(Verdict.Compatible, first.Status);
            Assert.AreEqual(0, first.Missing.Count);
            CollectionAssert.AreEqual(new[] { "10", "2" }, first.Trace.HeldPallets);
            CollectionAssert.AreEqual(new[] { "Z", "n" }, first.Trace.BatchesToInspect);
            CollectionAssert.AreEqual(new[] { "X", "a" }, first.Trace.UnknownBatches);
            CollectionAssert.AreEqual(original, links);
            CollectionAssert.AreEqual(new[] { "B", "A", "A", "a", "X", "X" }, reported);

            Array.Reverse(links);
            Array.Reverse(reported);
            var second = BerryTrace.Check(Ready, links, reported).Trace;
            CollectionAssert.AreEqual(first.Trace.HeldPallets, second.HeldPallets);
            CollectionAssert.AreEqual(first.Trace.BatchesToInspect, second.BatchesToInspect);
            CollectionAssert.AreEqual(first.Trace.UnknownBatches, second.UnknownBatches);
        }

        [Test]
        public void UnknownBatchAndEmptyInputs()
        {
            var unknown = BerryTrace.Check(Ready, Array.Empty<Link>(), new[] { "A" }).Trace;
            CollectionAssert.AreEqual(new[] { "A" }, unknown.UnknownBatches);
            Assert.AreEqual(0, unknown.HeldPallets.Count);
            Assert.AreEqual(0, unknown.BatchesToInspect.Count);
            var none = BerryTrace.Check(Ready, new[] { new Link("F", "A", "1") }, Array.Empty<string>()).Trace;
            Assert.AreEqual(0, none.HeldPallets.Count);
            Assert.AreEqual(0, none.UnknownBatches.Count);
            Assert.AreEqual(0, none.BatchesToInspect.Count);
        }

        [Test]
        public void InvalidData()
        {
            var ids = new[] { "A" };
            Assert.Throws<ArgumentNullException>(() => BerryTrace.Check(Ready, null, ids));
            Assert.Throws<ArgumentNullException>(() => BerryTrace.Check(Ready, Array.Empty<Link>(), null));
            Assert.Throws<ArgumentException>(() => BerryTrace.Check(Ready, Array.Empty<Link>(), new string[] { null }));
            Assert.Throws<ArgumentException>(() => BerryTrace.Check(Ready, new[] { new Link("", "A", "1") }, ids));
            Assert.Throws<ArgumentException>(() => BerryTrace.Check(Ready, new[] { new Link("F", " A", "1") }, ids));
            Assert.Throws<ArgumentException>(() => BerryTrace.Check(Ready, new[] { new Link("F", "A", "1\n2") }, ids));
            var conflict = new[] { new Link("F", "A", "1"), new Link("G", "A", "2") };
            Assert.Throws<ArgumentException>(() => BerryTrace.Check(Ready, conflict, ids));
        }

        [Test]
        public void UnknownEquipment()
        {
            foreach (var feature in new Feature?[] { null, (Feature)8 })
            {
                var result = BerryTrace.Check(feature, null, null);
                Assert.AreEqual(Verdict.Unknown, result.Status);
                Assert.AreEqual(0, result.Missing.Count);
                Assert.IsNull(result.Trace);
            }
        }

        [TestCase(Feature.Pallets, Feature.Refrigeration)]
        [TestCase(Feature.Refrigeration, Feature.Pallets)]
        [TestCase(Feature.None, Ready)]
        public void MissingEquipment(Feature declared, Feature missing)
        {
            var result = BerryTrace.Check(declared, null, null);
            Assert.AreEqual(Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Trace);
            var expected = missing == Ready ? new[] { Feature.Pallets, Feature.Refrigeration } : new[] { missing };
            CollectionAssert.AreEqual(expected, result.Missing);
        }
    }
}
