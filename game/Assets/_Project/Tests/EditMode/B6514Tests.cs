using System;
using Game.Gameplay;
using NUnit.Framework;
using Kit = Game.Gameplay.CinemaInventory.Manifest;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic kit IDs and scan events.
    public class B6514Tests
    {
        private static Kit Pack(string id, params string[] parts) => new Kit(id, parts);

        [Test]
        public void CompleteReturn()
        {
            var result = CinemaInventory.Reconcile(Feature.Pallets | Feature.Refrigeration,
                new[] { Pack("a", "01"), Pack("Z", "1") }, new[] { "1", "01" });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, result.Result.CompleteKits);
            Assert.IsEmpty(result.Result.MissingByKit);
            Assert.IsEmpty(result.Result.Foreign);
            Assert.IsEmpty(result.Result.Repeated);
        }

        [Test]
        public void DuplicateCannotReplaceCable()
        {
            var kits = new[] { Pack("B", "screen"), Pack("A", "lamp", "cable") };
            var report = CinemaInventory.Reconcile(Feature.Pallets, kits,
                new[] { "lamp", "lamp", "screen" }).Result;
            CollectionAssert.AreEqual(new[] { "B" }, report.CompleteKits);
            Assert.AreEqual(1, report.MissingByKit.Count);
            Assert.AreEqual("A", report.MissingByKit[0].KitId);
            CollectionAssert.AreEqual(new[] { "cable" }, report.MissingByKit[0].Serials);
            CollectionAssert.AreEqual(new[] { "lamp" }, report.Repeated);
        }

        [Test]
        public void NoScansMeansAllMissing()
        {
            var missing = CinemaInventory.Reconcile(Feature.Pallets,
                new[] { Pack("b", "x"), Pack("A", "a", "Z") }, Array.Empty<string>()).Result.MissingByKit;
            Assert.AreEqual(2, missing.Count);
            Assert.AreEqual("A", missing[0].KitId);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, missing[0].Serials);
            Assert.AreEqual("b", missing[1].KitId);
            CollectionAssert.AreEqual(new[] { "x" }, missing[1].Serials);
        }

        [Test]
        public void ScanOrderAndRepeatability()
        {
            var parts = new[] { "z", "B", "A" };
            var scans = new[] { "X", "A", "D", "X", "A", "X" };
            var kits = new[] { Pack("K", parts) };
            for (int i = 0; i < 2; i++)
            {
                var report = CinemaInventory.Reconcile(Feature.Pallets, kits, scans).Result;
                CollectionAssert.AreEqual(new[] { "X", "D" }, report.Foreign);
                CollectionAssert.AreEqual(new[] { "X", "A", "X" }, report.Repeated);
                CollectionAssert.AreEqual(new[] { "B", "z" }, report.MissingByKit[0].Serials);
                Assert.IsEmpty(report.CompleteKits);
            }
            CollectionAssert.AreEqual(new[] { "z", "B", "A" }, parts);
            CollectionAssert.AreEqual(new[] { "X", "A", "D", "X", "A", "X" }, scans);
        }

        private static void Blocked(Feature? declared, Verdict expected)
        {
            var result = CinemaInventory.Reconcile(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test] public void Unavailable() => Blocked(null, Verdict.Unknown);
        [Test] public void UnknownFlag() => Blocked((Feature)int.MaxValue, Verdict.Unknown);
        [Test] public void EmptyDeclaration() => Blocked(Feature.None, Verdict.Incompatible);
        [Test] public void NoPallets() => Blocked(Feature.LooseBulk, Verdict.Incompatible);

        private static void Invalid(params Kit[] kits) =>
            Assert.Throws<ArgumentException>(() => CinemaInventory.Reconcile(Feature.Pallets, kits, Array.Empty<string>()));

        [Test] public void ConflictingOwners() => Invalid(Pack("A", "x"), Pack("B", "x"));
        [Test] public void DuplicateSerial() => Invalid(Pack("A", "x", "x"));
        [Test] public void DuplicateKit() => Invalid(Pack("A", "x"), Pack("A", "y"));
        [Test] public void EmptyManifest() => Invalid();
        [Test] public void EmptyKit() => Invalid(Pack("A"));
        [Test] public void NullKit() => Invalid((Kit)null);
        [Test] public void NullParts() => Invalid(new Kit("A", null));
        [Test] public void BlankKitId() => Invalid(Pack(" ", "x"));
        [Test] public void NullSerial() => Invalid(Pack("A", (string)null));

        [Test]
        public void InvalidInputs()
        {
            var kits = new[] { Pack("A", "x") };
            Assert.Throws<ArgumentNullException>(() => CinemaInventory.Reconcile(Feature.Pallets, null, Array.Empty<string>()));
            Assert.Throws<ArgumentNullException>(() => CinemaInventory.Reconcile(Feature.Pallets, kits, null));
            Assert.Throws<ArgumentException>(() => CinemaInventory.Reconcile(Feature.Pallets, kits, new[] { "x", "x " }));
        }
    }
}
