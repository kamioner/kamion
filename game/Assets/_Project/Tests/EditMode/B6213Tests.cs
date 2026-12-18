using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GelatoReturns;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fixture IDs and sample manifests.
    public class B6213Tests
    {
        private const Feature Both = Feature.Pallets | Feature.Refrigeration;
        private static readonly Entry A = new Entry("box", "A");
        private static readonly Entry B = new Entry("box", "B");
        private static readonly Entry Extra = new Entry("BOX", "A");

        [Test]
        public void CorrectReturn()
        {
            var r = Reconcile(Both, new[] { A }, new[] { A });
            Assert.AreEqual(Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Reconciled, r.Status);
            Assert.AreEqual(Kind.Returned, r.Scans[0].Classification);
            Assert.AreEqual(0, r.Missing.Count);
        }

        [Test]
        public void FirstScanWinsEvenForForeignContainers()
        {
            var r = Reconcile(Both, new[] { A, new Entry("cold", "B") },
                new[] { B, A, Extra, new Entry("BOX", "B"), B });
            Assert.AreEqual(5, r.Scans.Count);
            Assert.AreEqual(Kind.OtherStore, r.Scans[0].Classification);
            Assert.AreEqual("A", r.Scans[0].IssuingStoreId);
            Assert.AreEqual("B", r.Scans[0].Scan.StoreId);
            Assert.AreEqual(Kind.Duplicate, r.Scans[1].Classification);
            Assert.AreEqual(Kind.Foreign, r.Scans[2].Classification);
            Assert.AreEqual(null, r.Scans[2].IssuingStoreId);
            Assert.AreEqual(Kind.Duplicate, r.Scans[3].Classification);
            Assert.AreEqual(Kind.Duplicate, r.Scans[4].Classification);
            Assert.AreEqual(1, r.Missing.Count);
            Assert.AreEqual("cold", r.Missing[0].ContainerId);
            Assert.AreEqual("B", r.Missing[0].StoreId);
        }

        [Test]
        public void RepeatableOrdinalOrderWithoutMutatingInputs()
        {
            var issued = new[] { new Entry("1", "a"), A, new Entry("Z", "A"), Extra };
            var scans = new[] { A, B };
            for (int pass = 0; pass < 2; pass++)
            {
                var r = Reconcile(Both, issued, scans);
                Assert.AreEqual(3, r.Missing.Count);
                Assert.AreEqual("BOX", r.Missing[0].ContainerId);
                Assert.AreEqual("Z", r.Missing[1].ContainerId);
                Assert.AreEqual("1", r.Missing[2].ContainerId);
                Assert.AreEqual(Kind.Returned, r.Scans[0].Classification);
                Assert.AreEqual(Kind.Duplicate, r.Scans[1].Classification);
                Assert.AreEqual("1", issued[0].ContainerId);
                Assert.AreEqual("A", scans[0].StoreId);
            }
        }

        [Test]
        public void EmptyLists()
        {
            var empty = new Entry[0];
            Assert.AreEqual(Outcome.Reconciled, Reconcile(Both, empty, empty).Status);
            Assert.AreEqual(Kind.Foreign, Reconcile(Both, empty, new[] { A }).Scans[0].Classification);
            Assert.AreEqual(1, Reconcile(Both, new[] { A }, empty).Missing.Count);
        }

        [Test]
        public void RejectsInvalidDataAtomically()
        {
            var valid = new[] { A };
            Invalid(null, valid);
            Invalid(valid, null);
            Invalid(new[] { A, A }, valid);
            Invalid(new[] { A, B }, valid);
            Invalid(new[] { default(Entry) }, valid);
            Invalid(new[] { new Entry(" ", "A") }, valid);
            Invalid(new[] { new Entry("box", " A") }, valid);
            Invalid(valid, new[] { A, new Entry("box", null) });
            Invalid(valid, new[] { new Entry("b\0x", "A") });
        }

        private static void Invalid(Entry[] issued, Entry[] scans)
        {
            var r = Reconcile(Both, issued, scans);
            Assert.AreEqual(Outcome.InvalidData, r.Status);
            Assert.AreEqual(0, r.Scans.Count);
            Assert.AreEqual(0, r.Missing.Count);
        }

        [Test]
        public void MissingDeclaration() => Blocked(null, Verdict.Unknown);

        [Test]
        public void UnknownFlag() => Blocked((Feature)int.MaxValue, Verdict.Unknown);

        [Test]
        public void PalletsOnly() => Blocked(Feature.Pallets, Verdict.Incompatible);

        [Test]
        public void RefrigerationOnly() => Blocked(Feature.Refrigeration, Verdict.Incompatible);

        private static void Blocked(Feature? declared, Verdict expected)
        {
            var r = Reconcile(declared, null, null);
            Assert.AreEqual(expected, r.Fit);
            Assert.AreEqual(Outcome.Blocked, r.Status);
            Assert.AreEqual(0, r.Scans.Count);
            Assert.AreEqual(0, r.Missing.Count);
        }
    }
}
