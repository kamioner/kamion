using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StandSplitReceipt;
using static Game.Gameplay.StandSplitReceipt.Decision;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample sector IDs and quantities.
    public class B5612Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PartialReceiptKeepsEventOrderAndInputs()
        {
            var sent = new[] { ("a", 6), ("A", 4) };
            var docs = new[] {
                new Document("z", ("a", 3, 1), ("A", 0, 2)),
                new Document("Z", ("A", 2, 0)),
                new Document("b", ("a", 3, 0))
            };
            var first = Settle(Pallets | CargoFit.Feature.LooseBulk, sent, docs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(new[] { Posted, Posted, ExceedsShipment }, first.Receipt.Decisions);
            Assert.AreEqual(new[] { "A", "a" }, first.Receipt.Sectors.Keys);
            Assert.AreEqual((3, 1, 2), first.Receipt.Sectors["a"]);
            Assert.AreEqual((2, 2, 0), first.Receipt.Sectors["A"]);
            var again = Settle(Pallets, sent, docs).Receipt;
            Assert.AreEqual(first.Receipt.Decisions, again.Decisions);
            Assert.AreEqual(first.Receipt.Sectors, again.Sectors);
            Assert.AreEqual(("a", 6), sent[0]);
            Assert.AreEqual("z", docs[0].Id);
            Assert.AreEqual(("a", 3, 1), docs[0].Lines[0]);
        }

        [Test]
        public void ReplayAndChangedPayloadDoNotPost()
        {
            var result = Settle(Pallets, new[] { ("A", 5), ("B", 2) }, new[] {
                new Document("1", ("A", 2, 0), ("B", 0, 1)),
                new Document("1", ("A", 2, 0), ("B", 1, 0)),
                new Document("2", ("A", 0, 3)),
                new Document("1", ("A", 2, 0), ("B", 0, 1)),
                new Document("1", ("B", 1, 0))
            }).Receipt;
            Assert.AreEqual(new[] { Posted, Conflict, Posted, Duplicate, Conflict }, result.Decisions);
            Assert.AreEqual((2, 3, 0), result.Sectors["A"]);
            Assert.AreEqual((0, 1, 1), result.Sectors["B"]);
        }

        [Test]
        public void LastLineOverLimitRejectsEntireDocument()
        {
            var bad = new Document("x", ("A", 1, 0), ("B", 1, 2));
            var result = Settle(Pallets, new[] { ("A", 2), ("B", 2) }, new[] {
                bad, bad, new Document("x", ("B", 1, 1)), new Document("y", ("A", 0, 2))
            }).Receipt;
            Assert.AreEqual(new[] { ExceedsShipment, Duplicate, Conflict, Posted }, result.Decisions);
            Assert.AreEqual((0, 2, 0), result.Sectors["A"]);
            Assert.AreEqual((0, 0, 2), result.Sectors["B"]);
        }

        [Test]
        public void MaximumCountsCannotWrap()
        {
            const int max = int.MaxValue;
            var result = Settle(Pallets, new[] { ("A", max) }, new[] {
                new Document("1", ("A", max, max)), new Document("2", ("A", max, 0)),
                new Document("3", ("A", 1, 0))
            }).Receipt;
            Assert.AreEqual(new[] { ExceedsShipment, Posted, ExceedsShipment }, result.Decisions);
            Assert.AreEqual((max, 0, 0), result.Sectors["A"]);
        }

        [Test]
        public void NoDocumentsLeavesAllOpen()
        {
            var result = Settle(Pallets, new[] { ("A", 2) }, Array.Empty<Document>()).Receipt;
            Assert.AreEqual((0, 0, 2), result.Sectors["A"]);
            Assert.AreEqual(0, result.Decisions.Count);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)9 })
            {
                var unknown = Settle(declared, null, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
                Assert.IsNull(unknown.Receipt);
            }
            var incompatible = Settle(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Receipt);
        }

        [Test]
        public void InvalidDefinitionsAreDataErrors()
        {
            var empty = Array.Empty<Document>();
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, new[] { ("A", 1) }, null));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, Array.Empty<(string, int)>(), empty));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { ("A", 1), ("A", 2) }, empty));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { (" ", 1) }, empty));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { ("A", 0) }, empty));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { ("A", -1) }, empty));
        }

        [Test]
        public void MalformedDocumentsAreDataErrors()
        {
            foreach (var doc in new[] {
                default(Document), new Document(" ", ("A", 1, 0)), new Document("x"),
                new Document("x", null), new Document("x", ("", 1, 0)),
                new Document("x", ("B", 1, 0)), new Document("x", ("A", -1, 1)),
                new Document("x", ("A", 1, -1)), new Document("x", ("A", 0, 0)),
                new Document("x", ("A", 2, 0), ("A", 0, 1))
            })
                Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { ("A", 1) }, new[] { doc }));
        }
    }
}
