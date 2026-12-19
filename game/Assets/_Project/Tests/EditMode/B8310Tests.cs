using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArchiveHandover;

namespace Game.Tests.EditMode
{
    public sealed class B8310Tests
    {
        // WORKING_VALUE
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CompleteDelivery()
        {
            var result = Compare(Pallets | CargoFit.Feature.Refrigeration, "A",
                new[] { ("1", "A"), ("2", "B") }, new[] { "1" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.IsEmpty(result.Result.Missing);
            CollectionAssert.IsEmpty(result.Result.Foreign);
            CollectionAssert.IsEmpty(result.Result.Unknown);
            CollectionAssert.IsEmpty(result.Result.Excess);
        }

        [Test]
        public void OnlyFirstScanClassifiesAndInputsAreReusable()
        {
            var manifest = new[] { ("a", "A"), ("Z", "B"), ("A", "A"), ("B", "C"), ("x", "A") };
            var scans = new[] { "Z", "Z", "u", "B", "x", "u", "d", "Z", "x" };
            var originalManifest = manifest.Clone();
            var originalScans = scans.Clone();
            for (int run = 0; run < 2; run++)
            {
                var report = Compare(Pallets, "A", manifest, scans).Result;
                CollectionAssert.AreEqual(new[] { "A", "a" }, report.Missing);
                CollectionAssert.AreEqual(new[] { ("Z", "B"), ("B", "C") }, report.Foreign);
                CollectionAssert.AreEqual(new[] { "u", "d" }, report.Unknown);
                CollectionAssert.AreEqual(new[] { "Z", "u", "Z", "x" }, report.Excess);
                CollectionAssert.AreEqual((Array)originalManifest, manifest);
                CollectionAssert.AreEqual((Array)originalScans, scans);
            }
        }

        [Test]
        public void NoScansLeavesOnlyRecipientCratesMissing()
        {
            var report = Compare(Pallets, "A", new[] { ("z", "A"), ("b", "B"), ("Y", "A") },
                Array.Empty<string>()).Result;
            CollectionAssert.AreEqual(new[] { "Y", "z" }, report.Missing);
            CollectionAssert.IsEmpty(report.Foreign);
            CollectionAssert.IsEmpty(report.Unknown);
            CollectionAssert.IsEmpty(report.Excess);
        }

        [Test]
        public void EmptyManifest()
        {
            var report = Compare(Pallets, "A", Array.Empty<(string, string)>(), new[] { "x", "x" }).Result;
            CollectionAssert.IsEmpty(report.Missing);
            CollectionAssert.AreEqual(new[] { "x" }, report.Unknown);
            CollectionAssert.AreEqual(new[] { "x" }, report.Excess);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None })
            {
                var result = Compare(feature, null, null, null);
                Assert.AreEqual(feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible
                    : CargoFit.Verdict.Unknown, result.Status);
                Assert.IsNull(result.Result);
            }
        }

        [Test]
        public void RejectsDuplicateDefinitions()
        {
            foreach (string branch in new[] { "A", "B" })
                Assert.Throws<ArgumentException>(() => Compare(Pallets, "A",
                    new[] { ("x", "A"), ("x", branch) }, Array.Empty<string>()));
        }

        [Test]
        public void RejectsInvalidInputs()
        {
            var manifest = Array.Empty<(string, string)>();
            var scans = Array.Empty<string>();
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, "A", null, scans));
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, "A", manifest, null));
            foreach (string id in new[] { null, "", " ", " x", "x " })
            {
                Assert.Throws<ArgumentException>(() => Compare(Pallets, id, manifest, scans));
                Assert.Throws<ArgumentException>(() => Compare(Pallets, "A", new[] { (id, "A") }, scans));
                Assert.Throws<ArgumentException>(() => Compare(Pallets, "A", new[] { ("x", id) }, scans));
                Assert.Throws<ArgumentException>(() => Compare(Pallets, "A", manifest, new[] { id }));
            }
        }
    }
}
