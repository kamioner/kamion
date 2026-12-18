using System;
using Game.Gameplay;
using NUnit.Framework;
using Entry = Game.Gameplay.OrchestraReceipt.Entry;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public sealed class B4511Tests
    {
        // WORKING_VALUE: synthetic hall, cases and seals.
        static readonly Entry A = new Entry("A", "S");
        static readonly Entry Wrong = new Entry("A", "s");

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.Refrigeration, Verdict.Incompatible)]
        public void GateSkipsInput(Feature? declared, Verdict expected)
        {
            var result = OrchestraReceipt.Check(declared, null, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Receipt);
        }

        [Test]
        public void RepeatedMatchIsNeutral()
        {
            var result = OrchestraReceipt.Check(Feature.Pallets | Feature.Refrigeration,
                "H", new[] { A }, new[] { A, A });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual("H", result.Receipt.HallId);
            Assert.IsTrue(result.Receipt.CanConfirm);
            CollectionAssert.AreEqual(new[] { "A" }, result.Receipt.Accepted);
        }

        [Test]
        public void SeparatesCasesWithoutReorderingInputs()
        {
            var b = new Entry("B", "T");
            var c = new Entry("C", "U");
            var manifest = new[] { b, A, c, new Entry("D", "V") };
            var scans = new[] { c, Wrong, new Entry("a", "S"), b, Wrong };
            var original = (Entry[])scans.Clone();
            var plan = OrchestraReceipt.Check(Feature.Pallets, "H", manifest, scans).Receipt;
            Assert.IsFalse(plan.CanConfirm);
            CollectionAssert.AreEqual(new[] { "D" }, plan.Missing);
            CollectionAssert.AreEqual(new[] { "a" }, plan.Foreign);
            CollectionAssert.AreEqual(new[] { "A" }, plan.Mismatched);
            CollectionAssert.AreEqual(new[] { "C", "B" }, plan.Accepted);
            CollectionAssert.IsEmpty(plan.Conflicting);
            CollectionAssert.AreEqual(original, scans);
            CollectionAssert.AreEqual(new[] { b, A, c, new Entry("D", "V") }, manifest);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ConflictCannotBeClearedByRescanning(bool correctFirst)
        {
            var scans = correctFirst ? new[] { A, Wrong, A } : new[] { Wrong, A, Wrong };
            var plan = OrchestraReceipt.Check(Feature.Pallets, "H", new[] { A }, scans).Receipt;
            Assert.IsFalse(plan.CanConfirm);
            CollectionAssert.AreEqual(new[] { "A" }, plan.Conflicting);
            CollectionAssert.IsEmpty(plan.Accepted);
            CollectionAssert.IsEmpty(plan.Mismatched);
            CollectionAssert.IsEmpty(plan.Missing);
        }

        [Test]
        public void ForeignConflictRemainsVisible()
        {
            var scans = new[] { A, new Entry("X", "T"), new Entry("X", "U") };
            var plan = OrchestraReceipt.Check(Feature.Pallets, "H", new[] { A }, scans).Receipt;
            CollectionAssert.AreEqual(new[] { "X" }, plan.Foreign);
            CollectionAssert.AreEqual(new[] { "X" }, plan.Conflicting);
            Assert.IsFalse(plan.CanConfirm);
        }

        [Test]
        public void NoScansLeavesOrdinalMissingList()
        {
            var manifest = new[] { new Entry("a", "T"), A };
            var plan = OrchestraReceipt.Check(Feature.Pallets, "H", manifest, Array.Empty<Entry>()).Receipt;
            CollectionAssert.AreEqual(new[] { "A", "a" }, plan.Missing);
            Assert.IsFalse(plan.CanConfirm);
        }

        [Test]
        public void InvalidDefinitionsAndReadingsAreDataErrors()
        {
            const Feature p = Feature.Pallets;
            var valid = new[] { A };
            Assert.Throws<ArgumentNullException>(() => OrchestraReceipt.Check(p, "H", null, valid));
            Assert.Throws<ArgumentNullException>(() => OrchestraReceipt.Check(p, "H", valid, null));
            Assert.Throws<ArgumentException>(() => OrchestraReceipt.Check(p, " ", valid, valid));
            Assert.Throws<ArgumentException>(() => OrchestraReceipt.Check(p, "H", Array.Empty<Entry>(), valid));
            Assert.Throws<ArgumentException>(() => OrchestraReceipt.Check(p, "H", new[] { A, A }, valid));
            Assert.Throws<ArgumentException>(() => OrchestraReceipt.Check(p, "H", new[] { A, Wrong }, valid));
            foreach (var bad in new[] { default(Entry), new Entry("", "S"), new Entry("A", " ") })
            {
                Assert.Throws<ArgumentException>(() => OrchestraReceipt.Check(p, "H", new[] { bad }, valid));
                Assert.Throws<ArgumentException>(() => OrchestraReceipt.Check(p, "H", valid, new[] { bad }));
            }
        }
    }
}
