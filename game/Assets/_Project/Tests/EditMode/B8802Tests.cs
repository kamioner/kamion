using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ReliefMapKey;

namespace Game.Tests.EditMode
{
    [Category("WORKING_VALUE")]
    public class B8802Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ReassignsFirstMapToFreeTheOnlyOptionForSecond()
        {
            var maps = new[] { new Map("A", new[] { "X", "Y" }), new Map("B", new[] { "X" }) };
            var result = Assign(Pallets, maps, new[] { new Legend("1", "X"), new Legend("2", "Y") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Complete, result.Status);
            CollectionAssert.AreEqual(new[] { ("A", "2"), ("B", "1") }, result.Matches);
            Assert.IsEmpty(result.UnmatchedMapIds);
        }

        [Test]
        public void ReportsShortageWithoutReusingBoard()
        {
            var maps = new[] { new Map("D", Array.Empty<string>()), new Map("C", new[] { "x" }),
                new Map("B", new[] { "X" }), new Map("A", new[] { "X" }) };
            var result = Assign(Pallets, maps, new[] { new Legend("1", "X") });
            Assert.AreEqual(Outcome.Partial, result.Status);
            CollectionAssert.AreEqual(new[] { ("A", "1") }, result.Matches);
            CollectionAssert.AreEqual(new[] { "B", "C", "D" }, result.UnmatchedMapIds);
        }

        [Test]
        public void EmptyOrderIsComplete()
        {
            var result = Assign(Pallets, Array.Empty<Map>(), Array.Empty<Legend>());
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.IsEmpty(result.Matches);
            Assert.IsEmpty(result.UnmatchedMapIds);
        }

        [Test]
        public void UsesOrdinalIdsRegardlessOfInputOrderAndPreservesInputs()
        {
            var codes = new[] { "Y", "X" };
            var maps = new[] { new Map("a", codes), new Map("Z", codes) };
            var legends = new[] { new Legend("b", "X"), new Legend("B", "X") };
            var first = Assign(Pallets, maps, legends);
            var second = Assign(Pallets, new[] { maps[1], maps[0] }, new[] { legends[1], legends[0] });
            CollectionAssert.AreEqual(new[] { ("Z", "b"), ("a", "B") }, first.Matches);
            CollectionAssert.AreEqual(first.Matches, second.Matches);
            Assert.AreEqual("a", maps[0].Id);
            Assert.AreEqual("b", legends[0].Id);
            CollectionAssert.AreEqual(new[] { "Y", "X" }, codes);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void ChecksCargoBeforeInputs(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Assign(declared, null, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(Outcome.NotRun, result.Status);
            Assert.IsEmpty(result.Matches);
            Assert.IsEmpty(result.UnmatchedMapIds);
        }

        [Test]
        public void RejectsMalformedInputsBeforeMatching()
        {
            var map = new Map("A", new[] { "X" });
            var legend = new Legend("1", "X");
            var maps = new[] { map };
            var legends = new[] { legend };
            Assert.AreEqual(Outcome.InvalidData, Assign(Pallets, null, legends).Status);
            Assert.AreEqual(Outcome.InvalidData, Assign(Pallets, maps, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Assign(Pallets, maps, new[] { legend, legend }).Status);
            Assert.AreEqual(Outcome.InvalidData, Assign(Pallets, maps, new[] { new Legend(" ", "X") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Assign(Pallets, maps, new[] { new Legend("1", null) }).Status);
            foreach (var invalid in new[] { map, new Map(" ", new[] { "X" }), new Map("B", null),
                new Map("B", new[] { "" }), new Map("B", new[] { "X", "X" }) })
            {
                var result = Assign(Pallets, new[] { map, invalid }, legends);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsEmpty(result.Matches);
            }
        }
    }
}
