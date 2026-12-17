using System;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.DockTransferLink;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs and declarations are synthetic.
    public class B2101Tests
    {
        [Test]
        public void GatesBeforeReadingInputs()
        {
            var unknown = Calculate(null, null, null);
            var missing = Calculate(Feature.None, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.AreEqual(Verdict.Incompatible, missing.Status);
            Assert.AreEqual(0, unknown.Rows.Count);
            Assert.AreEqual(0, missing.Rows.Count);
        }

        [Test]
        public void LinksOnlyManifestRowsAndDeduplicatesPairs()
        {
            var ids = new[] { "B", "A", "C", "a" };
            var pairs = new[] {
                new Assignment("C", "k"), new Assignment("B", "X"),
                new Assignment("A", "Y"), new Assignment("C", "K"),
                new Assignment("A", "Y"), new Assignment("D", "Z")
            };
            var result = Calculate(Feature.Pallets, ids, pairs);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            var rows = result.Rows;
            Assert.AreEqual(4, rows.Count);
            Assert.AreEqual("B", rows[0].ShipmentId);
            Assert.AreEqual(LinkState.Assigned, rows[0].State);
            Assert.AreEqual("X", rows[0].TripId);
            Assert.AreEqual(LinkState.Assigned, rows[1].State);
            Assert.AreEqual("Y", rows[1].TripId);
            Assert.AreEqual(LinkState.Conflict, rows[2].State);
            Assert.AreEqual(null, rows[2].TripId);
            Assert.AreEqual(2, rows[2].TripIds.Count);
            Assert.AreEqual("K", rows[2].TripIds[0]);
            Assert.AreEqual("k", rows[2].TripIds[1]);
            Assert.AreEqual(LinkState.Unassigned, rows[3].State);
            Assert.AreEqual(0, rows[3].TripIds.Count);
            Assert.AreEqual("B", ids[0]);
            Assert.AreEqual("k", pairs[0].TripId);
            Array.Reverse(pairs);
            var reversed = Calculate(Feature.Pallets, ids, pairs);
            Assert.AreEqual("K", reversed.Rows[2].TripIds[0]);
            Assert.AreEqual("k", rows[2].TripIds[1]);
        }

        [Test]
        public void RejectsMalformedInputs()
        {
            var empty = Array.Empty<Assignment>();
            var ids = new[] { "A" };
            Assert.Throws<ArgumentNullException>(() => Calculate(Feature.Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Calculate(Feature.Pallets, ids, null));
            Assert.Throws<ArgumentException>(() => Calculate(Feature.Pallets, new[] { "A", "A" }, empty));
            Assert.Throws<ArgumentException>(() => Calculate(Feature.Pallets, new[] { " " }, empty));
            Assert.Throws<ArgumentException>(() => Calculate(Feature.Pallets, ids, new[] { default(Assignment) }));
            Assert.Throws<ArgumentException>(() => Calculate(Feature.Pallets, ids, new[] { new Assignment("A", "") }));
        }
    }
}
