using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FlaxOilSort;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all fixtures use synthetic masses in grams.
    public class B6906Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void GroupsAcrossBatchesWithoutChangingInputs()
        {
            var batches = new[] { new Batch("a", 900), new Batch("Z", 500), new Batch("A", 10) };
            var events = new[] {
                new Rejection("3", "a", "stones", 50),
                new Rejection("1", "Z", "stones", 30),
                new Rejection("2", "a", "dust", 100)
            };
            var original = events.ToArray();
            var initial = batches.ToArray();
            var run = Sort(Pallets | Feature.LooseBulk, batches, events);
            Assert.AreEqual(Verdict.Compatible, run.Verdict);
            Assert.IsFalse(run.ExceedsMass);
            var result = run.Output;
            Assert.AreEqual("A,Z,a", string.Join(",", result.AcceptedByBatchGrams.Keys));
            Assert.AreEqual("dust,stones", string.Join(",", result.RejectedByReasonGrams.Keys));
            Assert.AreEqual(750L, result.AcceptedByBatchGrams["a"]);
            Assert.AreEqual(470L, result.AcceptedByBatchGrams["Z"]);
            Assert.AreEqual(10L, result.AcceptedByBatchGrams["A"]);
            Assert.AreEqual(80L, result.RejectedByReasonGrams["stones"]);
            Assert.AreEqual(100L, result.RejectedByReasonGrams["dust"]);
            var again = Sort(Pallets | Feature.LooseBulk, batches, events).Output;
            Assert.IsTrue(result.AcceptedByBatchGrams.SequenceEqual(again.AcceptedByBatchGrams));
            Assert.IsTrue(result.RejectedByReasonGrams.SequenceEqual(again.RejectedByReasonGrams));
            Assert.IsTrue(original.SequenceEqual(events));
            Assert.IsTrue(initial.SequenceEqual(batches));
        }

        [Test]
        public void AllowsFullRejectionAndDetectsOneExtraGram()
        {
            var batches = new[] { new Batch("A", long.MaxValue) };
            var first = new Rejection("z", "A", "dust", long.MaxValue - 1);
            var last = new Rejection("a", "A", "dust", 1);
            var full = Sort(Pallets, batches, new[] { first, last });
            Assert.IsFalse(full.ExceedsMass);
            Assert.AreEqual(0L, full.Output.AcceptedByBatchGrams["A"]);
            Assert.AreEqual(long.MaxValue, full.Output.RejectedByReasonGrams["dust"]);
            var over = Sort(Pallets, batches, new[] { first, new Rejection("a", "A", "dust", 2) });
            Assert.IsTrue(over.ExceedsMass);
            Assert.IsNull(over.Output);
        }

        [Test]
        public void RejectsForeignBatchAndDuplicateIds()
        {
            var a = new Batch("A", 10);
            var both = new[] { a, new Batch("B", 10) };
            var r = new Rejection("r", "A", "dust", 1);
            Assert.Throws<ArgumentException>(() => Sort(Pallets, new[] { a, a }, Array.Empty<Rejection>()));
            Assert.Throws<ArgumentException>(() => Sort(Pallets, both, new[] { r, new Rejection("r", "B", "dust", 1) }));
            Assert.Throws<ArgumentException>(() => Sort(Pallets, both, new[] { new Rejection("r", "a", "dust", 1) }));
        }

        [Test]
        public void ValidatesMassIdsAndReason()
        {
            var a = new[] { new Batch("A", 1) };
            var empty = Array.Empty<Rejection>();
            Assert.Throws<ArgumentNullException>(() => Sort(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Sort(Pallets, a, null));
            Assert.Throws<ArgumentException>(() => Sort(Pallets, new[] { new Batch(" ", 1) }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Sort(Pallets, new[] { new Batch("A", 0) }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Sort(Pallets, a, new[] { new Rejection("r", "A", "dust", -1) }));
            Assert.Throws<ArgumentException>(() => Sort(Pallets, a, new[] { new Rejection(null, "A", "dust", 1) }));
            Assert.Throws<ArgumentException>(() => Sort(Pallets, a, new[] { new Rejection("r", "A", " ", 1) }));
            Assert.AreEqual(1L, Sort(Pallets, a, empty).Output.AcceptedByBatchGrams["A"]);
        }

        [Test]
        public void ChecksReasonOverflowAcrossBatches()
        {
            var batches = new[] { new Batch("A", long.MaxValue), new Batch("B", 1) };
            var events = new[] { new Rejection("z", "A", "dust", long.MaxValue), new Rejection("a", "B", "dust", 1) };
            Assert.Throws<OverflowException>(() => Sort(Pallets, batches, events));
        }

        [Test]
        public void StopsBeforeReadingInputsForUnsupportedCargo()
        {
            var unknown = Sort(null, null, null);
            var incompatible = Sort(Feature.Refrigeration, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Output);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Verdict);
            Assert.IsNull(incompatible.Output);
        }
    }
}
