using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.QuarryBatchTrace;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE scenarios
    public class B3511Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void DiamondReturnsOneShipment()
        {
            var batches = new[] { "D", "C", "A", "B" };
            var links = new[] { ("C", "D"), ("A", "B"), ("B", "D"), ("A", "C") };
            var loads = new[] { ("W", "D") };
            var result = Trace(Bulk, "A", batches, links, loads);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual(new[] { "W" }, result.ShipmentIds);
            Assert.AreEqual(new[] { "D", "C", "A", "B" }, batches);
            Assert.AreEqual(new[] { ("C", "D"), ("A", "B"), ("B", "D"), ("A", "C") }, links);
            Assert.AreEqual(new[] { ("W", "D") }, loads);
        }

        [Test]
        public void DirectAndIndirectLoadsAreUniqueAndOrdinal()
        {
            var result = Trace(Bulk, "B", new[] { "A", "B", "C", "D" },
                new[] { ("A", "B"), ("B", "C"), ("D", "C") },
                new[] { ("a", "C"), ("Z", "B"), ("a", "B"), ("X", "A"), ("Y", "D") });
            Assert.AreEqual(new[] { "Z", "a" }, result.ShipmentIds);
        }

        [Test]
        public void NoDownstreamLoads()
        {
            var result = Trace(Bulk, "B", new[] { "A", "B" },
                new[] { ("A", "B") }, new[] { ("W", "A") });
            Assert.AreEqual(Outcome.NoShipments, result.Status);
            Assert.AreEqual(0, result.ShipmentIds.Count);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Trace(null, null, null, null, null);
            var incompatible = Trace(CargoFit.Feature.Pallets, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotChecked, unknown.Status);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.NotChecked, incompatible.Status);
        }

        [Test]
        public void RejectsDisconnectedCycle()
        {
            var result = Trace(Bulk, "A", new[] { "A", "B", "C" },
                new[] { ("B", "C"), ("C", "B") }, new[] { ("W", "A") });
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
        }

        [TestCase("A", "A", "A", "W", "A")]
        [TestCase("X", "A", "B", "W", "A")]
        [TestCase("A", "X", "B", "W", "A")]
        [TestCase("A", "A", "X", "W", "A")]
        [TestCase("A", "A", "B", "W", "X")]
        [TestCase("A", "A", "B", " ", "A")]
        [TestCase("A", null, "B", "W", "A")]
        public void RejectsInvalidReferences(string source, string from, string to, string id, string batch)
        {
            var result = Trace(Bulk, source, new[] { "A", "B" },
                new[] { (from, to) }, new[] { ("OK", "A"), (id, batch) });
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.AreEqual(0, result.ShipmentIds.Count);
        }

        [TestCase("A")]
        [TestCase("")]
        [TestCase(null)]
        public void RejectsInvalidBatch(string other)
        {
            var result = Trace(Bulk, "A", new[] { "A", other },
                Array.Empty<(string, string)>(), Array.Empty<(string, string)>());
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
        }
    }
}
