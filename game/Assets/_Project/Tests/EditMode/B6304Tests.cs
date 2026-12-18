using System;
using Game.Gameplay;
using NUnit.Framework;
using A = Game.Gameplay.FoldCrateAdapters;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all series, quantities and declarations are test fixtures.
    public sealed class B6304Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;

        [Test]
        public void DirectThenLastPieceIsRepeatable()
        {
            var stack = new[] { "A", "B", "A" };
            var rules = new[] { new A.Rule("B", "A", "X"), new A.Rule("A", "B") };
            var stock = new[] { new A.Stock("X", 1) };
            for (int i = 0; i < 2; i++)
            {
                var result = A.Check(P | CargoFit.Feature.Refrigeration, stack, rules, stock);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
                Assert.IsNull(result.Operation.FirstImpossible);
                var contacts = result.Operation.Contacts;
                Assert.AreEqual(2, contacts.Count);
                Assert.AreEqual(A.ContactKind.Direct, contacts[0].Kind);
                Assert.IsNull(contacts[0].AdapterId);
                Assert.AreEqual(A.ContactKind.Adapted, contacts[1].Kind);
                Assert.AreEqual("X", contacts[1].AdapterId);
            }
            CollectionAssert.AreEqual(new[] { "A", "B", "A" }, stack);
            Assert.AreEqual("B", rules[0].Lower);
            Assert.AreEqual(1, stock[0].Count);
        }

        [Test]
        public void ReversePairNeedsItsOwnRule()
        {
            var op = A.Check(P, new[] { "A", "B", "A", "C" },
                new[] { new A.Rule("A", "B") }, Array.Empty<A.Stock>()).Operation;
            Assert.AreEqual(2, op.Contacts.Count);
            var failure = op.FirstImpossible.Value;
            Assert.AreEqual(A.ContactKind.MissingRule, failure.Kind);
            Assert.AreEqual(1, failure.LowerIndex);
            Assert.AreEqual("B", failure.Lower);
            Assert.AreEqual("A", failure.Upper);
            Assert.IsNull(failure.AdapterId);
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        public void SharedStockStopsBeforeLaterMissingRule(int count, int index)
        {
            var op = A.Check(P, new[] { "A", "a", "C", "D" },
                new[] { new A.Rule("A", "a", "X"), new A.Rule("a", "C", "X") },
                new[] { new A.Stock("x", int.MaxValue), new A.Stock("X", count) }).Operation;
            Assert.AreEqual(index + 1, op.Contacts.Count);
            Assert.AreEqual(index, op.FirstImpossible.Value.LowerIndex);
            Assert.AreEqual(A.ContactKind.Exhausted, op.FirstImpossible.Value.Kind);
            Assert.AreEqual("X", op.FirstImpossible.Value.AdapterId);
        }

        [Test]
        public void OneCrateNeedsNoContact()
        {
            var op = A.Check(P, new[] { "A" }, Array.Empty<A.Rule>(), Array.Empty<A.Stock>()).Operation;
            Assert.IsEmpty(op.Contacts);
            Assert.IsNull(op.FirstImpossible);
        }

        [Test]
        public void MaximumStockCanBeUsed()
        {
            var op = A.Check(P, new[] { "A", "A" }, new[] { new A.Rule("A", "A", "X") },
                new[] { new A.Stock("X", int.MaxValue) }).Operation;
            Assert.AreEqual(A.ContactKind.Adapted, op.Contacts[0].Kind);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = A.Check(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Operation);
            var flags = A.Check((CargoFit.Feature)9, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, flags.Verdict);
            Assert.IsNull(flags.Operation);
            var incompatible = A.Check(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.IsNull(incompatible.Operation);
        }

        [Test]
        public void InvalidDataRejectedEvenBeyondFirstFailure()
        {
            var stack = new[] { "A", "B" };
            var rules = Array.Empty<A.Rule>();
            var stock = Array.Empty<A.Stock>();
            var rule = new A.Rule("C", "D");
            var item = new A.Stock("X", 1);
            Assert.Throws<ArgumentException>(() => A.Check(P, null, rules, stock));
            Assert.Throws<ArgumentNullException>(() => A.Check(P, stack, null, stock));
            Assert.Throws<ArgumentNullException>(() => A.Check(P, stack, rules, null));
            Assert.Throws<ArgumentException>(() => A.Check(P, Array.Empty<string>(), rules, stock));
            Assert.Throws<ArgumentException>(() => A.Check(P, new[] { "A", "B", " " }, rules, stock));
            Assert.Throws<ArgumentException>(() => A.Check(P, stack, new[] { rule, rule }, stock));
            Assert.Throws<ArgumentException>(() => A.Check(P, stack, new[] { default(A.Rule) }, stock));
            Assert.Throws<ArgumentException>(() => A.Check(P, stack, new[] { new A.Rule("C", "D", "X") }, stock));
            Assert.Throws<ArgumentException>(() => A.Check(P, stack, rules, new[] { item, item }));
            Assert.Throws<ArgumentException>(() => A.Check(P, stack, rules, new[] { new A.Stock("X", -1) }));
            Assert.Throws<ArgumentException>(() => A.Check(P, stack, rules, new[] { new A.Stock(" X", 0) }));
        }
    }
}
