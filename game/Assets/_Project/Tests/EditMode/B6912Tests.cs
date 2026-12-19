using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FlaxOilClaims;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic manifests and scan sequences.
    public class B6912Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CountsOncePerCartonAndKeepsUndamagedStore()
        {
            var cartons = new[] { "x", "X" };
            var manifest = new[]
            {
                new StoreManifest("a", cartons),
                new StoreManifest("Z", new[] { "z" }),
                new StoreManifest("B", new[] { "b", "c" })
            };
            var scans = new[] { "x", "c", "x", "b", "c" };
            var first = Reconcile(Pallets | CargoFit.Feature.Refrigeration, manifest, scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(3, first.Stores.Count);
            Check(first.Stores[0], "B", 0, 2);
            Check(first.Stores[1], "Z", 1, 0);
            Check(first.Stores[2], "a", 1, 1);
            CollectionAssert.AreEqual(first.Stores, Reconcile(Pallets, manifest, scans).Stores);
            Assert.AreEqual("a", manifest[0].StoreId);
            CollectionAssert.AreEqual(new[] { "x", "X" }, cartons);
            CollectionAssert.AreEqual(new[] { "x", "c", "x", "b", "c" }, scans);
        }

        private static void Check(StoreResult row, string id, int good, int damaged)
        {
            Assert.AreEqual(id, row.StoreId);
            Assert.AreEqual(good, row.Good);
            Assert.AreEqual(damaged, row.Damaged);
        }

        [Test]
        public void NoScansIncludesEmptyStore()
        {
            var empty = Array.Empty<string>();
            var manifest = new[] { new StoreManifest("A", empty), new StoreManifest("B", new[] { "b" }) };
            var rows = Reconcile(Pallets, manifest, empty).Stores;
            Check(rows[0], "A", 0, 0);
            Check(rows[1], "B", 1, 0);
            Assert.IsEmpty(Reconcile(Pallets, Array.Empty<StoreManifest>(), empty).Stores);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void StopsBeforeReadingData(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Reconcile(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Stores);
        }

        [Test]
        public void ReportsFirstForeignScanInEventOrder()
        {
            var manifest = new[] { new StoreManifest("A", new[] { "x" }) };
            var error = Assert.Throws<ArgumentException>(() =>
                Reconcile(Pallets, manifest, new[] { "x", "x", "X", "A" }));
            StringAssert.Contains("Unknown carton: X", error.Message);
        }

        [Test]
        public void RejectsDuplicateDefinitions()
        {
            var a = new StoreManifest("A", new[] { "x" });
            var empty = Array.Empty<string>();
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets,
                new[] { a, new StoreManifest("A", empty) }, empty));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets,
                new[] { a, new StoreManifest("B", new[] { "x" }) }, empty));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets,
                new[] { new StoreManifest("B", new[] { "x", "x" }) }, empty));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase(" x")]
        public void RejectsInvalidIds(string id)
        {
            var empty = Array.Empty<string>();
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets,
                new[] { new StoreManifest(id, empty) }, empty));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets,
                new[] { new StoreManifest("A", new[] { id }) }, empty));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets,
                Array.Empty<StoreManifest>(), new[] { id }));
        }

        [Test]
        public void RejectsMissingCollections()
        {
            Assert.Throws<ArgumentNullException>(() => Reconcile(Pallets, null, Array.Empty<string>()));
            Assert.Throws<ArgumentNullException>(() => Reconcile(Pallets, Array.Empty<StoreManifest>(), null));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets,
                new[] { new StoreManifest("A", null) }, Array.Empty<string>()));
        }
    }
}
