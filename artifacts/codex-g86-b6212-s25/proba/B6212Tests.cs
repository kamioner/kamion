using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GelatoReceipt;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic delivery, decisions and reasons.
    public class B6212Tests
    {
        private const Feature Both = Feature.Pallets | Feature.Refrigeration;

        private static void Invalid(Item[] items, params Entry[] entries)
        {
            var result = Reconcile(Both, items, entries);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.InvalidDocument, result.State);
            Assert.AreEqual(0, result.Lines.Count);
        }

        [Test]
        public void TwoRefusalsPreserveReasonsAndBalanceForEveryItem()
        {
            var items = new[] { new Item("a", 4), new Item("Z", 12) };
            var entries = new[]
            {
                new Entry("Z", Decision.Accept, 5),
                new Entry("Z", Decision.Refuse, 2, "opakowanie"),
                new Entry("Z", Decision.Refuse, 3, "temperatura")
            };
            var before = (Entry[])entries.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Reconcile(Both, items, entries);
                Assert.AreEqual(Status.Valid, result.State);
                Assert.AreEqual(Verdict.Compatible, result.Fit);
                Assert.AreEqual(2, result.Lines.Count);
                var z = result.Lines[0];
                Assert.AreEqual("Z", z.Id);
                Assert.AreEqual(5, z.Accepted);
                Assert.AreEqual(5, z.Refused);
                Assert.AreEqual(2, z.Unsettled);
                Assert.AreEqual(12, z.Accepted + z.Refused + z.Unsettled);
                CollectionAssert.AreEqual(new[] { before[1], before[2] }, z.Refusals);
                var a = result.Lines[1];
                Assert.AreEqual("a", a.Id);
                Assert.AreEqual(4, a.Unsettled);
                Assert.AreEqual(4, a.Accepted + a.Refused + a.Unsettled);
                CollectionAssert.AreEqual(before, entries);
                CollectionAssert.AreEqual(new[] { new Item("a", 4), new Item("Z", 12) }, items);
            }
        }

        [Test]
        public void EmptyDocumentLeavesAllUnsettled()
        {
            var result = Reconcile(Both, new[] { new Item("A", 1) }, Array.Empty<Entry>());
            Assert.AreEqual(Status.Valid, result.State);
            Assert.AreEqual(1, result.Lines[0].Unsettled);
        }

        [Test]
        public void ExactLimitAndOneMore()
        {
            var items = new[] { new Item("A", int.MaxValue) };
            var first = new Entry("A", Decision.Accept, int.MaxValue - 1);
            var last = new Entry("A", Decision.Refuse, 1, "szkoda");
            var result = Reconcile(Both, items, new[] { first, last });
            Assert.AreEqual(Status.Valid, result.State);
            Assert.AreEqual(0, result.Lines[0].Unsettled);
            Assert.AreEqual(int.MaxValue, result.Lines[0].Accepted + result.Lines[0].Refused);
            Invalid(items, first, last, last);
            Invalid(items, first, new Entry("A", Decision.Accept, 2));
        }

        [TestCase("B")]
        [TestCase("a")]
        [TestCase(null)]
        public void ForeignItemCancelsWholeDocument(string id)
        {
            Invalid(new[] { new Item("A", 2) }, new Entry("A", Decision.Accept, 1),
                new Entry(id, Decision.Refuse, 1, "szkoda"));
        }

        [Test]
        public void InvalidDeliveryOrMissingDocument()
        {
            var a = new Item("A", 1);
            Invalid(null);
            Invalid(Array.Empty<Item>());
            Invalid(new[] { a }, null);
            Invalid(new[] { a, a });
            Invalid(new[] { new Item(null, 1) });
            Invalid(new[] { new Item(" ", 1) });
            Invalid(new[] { new Item(" A", 1) });
            Invalid(new[] { new Item("A", 0) });
            Invalid(new[] { new Item("A", -1) });
        }

        [Test]
        public void InvalidDecisions()
        {
            var items = new[] { new Item("A", 2) };
            Invalid(items, new Entry("A", Decision.Accept, 0));
            Invalid(items, new Entry("A", Decision.Refuse, -1, "szkoda"));
            Invalid(items, new Entry("A", Decision.Refuse, 1));
            Invalid(items, new Entry("A", Decision.Refuse, 1, " "));
            Invalid(items, new Entry("A", Decision.Accept, 1, "szkoda"));
            Invalid(items, new Entry("A", (Decision)99, 1));
        }

        [Test]
        public void MissingDeclarationPrecedesDocumentValidation()
        {
            var result = Reconcile(null, null, null);
            Assert.AreEqual(Verdict.Unknown, result.Fit);
            Assert.AreEqual(Status.Blocked, result.State);
            Assert.AreEqual(0, result.Lines.Count);
        }

        [TestCase(Feature.Pallets)]
        [TestCase(Feature.Refrigeration)]
        public void SingleFeatureCannotReceive(Feature declared)
        {
            var result = Reconcile(declared, new[] { new Item("A", 1) },
                new[] { new Entry("A", Decision.Accept, 1) });
            Assert.AreEqual(Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Status.Blocked, result.State);
            Assert.AreEqual(0, result.Lines.Count);
        }
    }
}
