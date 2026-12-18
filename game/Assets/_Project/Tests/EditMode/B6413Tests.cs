using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.EditionProof;
using static Game.Gameplay.EditionProof.Disposition;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic labels and manifests.
    public class B6413Tests
    {
        private static Scan Label(string carton, string point = "P", string title = "T",
            string edition = "E") => new Scan(point, title, edition, carton);

        private static Receipt Read(string[] manifest, params Scan[] scans) =>
            Check(Pallets, "P", "T", "E", manifest, scans).Result;

        [Test]
        public void CompleteDeliveryPreservesScanOrder()
        {
            var result = Check(Pallets | Refrigeration, "P", "T", "E",
                new[] { "A", "B" }, new[] { Label("B"), Label("A") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsEmpty(result.Result.Missing);
            CollectionAssert.AreEqual(new[] { "B", "A" }, result.Result.Events.Select(e => e.Scan.CartonId));
            CollectionAssert.AreEqual(new[] { Accepted, Accepted }, result.Result.Events.Select(e => e.Status));
        }

        [TestCase("p", "T", "E", "A")]
        [TestCase("P", "t", "E", "A")]
        [TestCase("P", "T", "e", "A")]
        [TestCase("P", "T", "E", "a")]
        public void ForeignThenRepeatedLeavesShortage(string point, string title, string edition, string carton)
        {
            var scan = new Scan(point, title, edition, carton);
            var receipt = Read(new[] { "A" }, scan, scan);
            CollectionAssert.AreEqual(new[] { Foreign, Repeated }, receipt.Events.Select(e => e.Status));
            CollectionAssert.AreEqual(new[] { "A" }, receipt.Missing);
        }

        [Test]
        public void CorrectedEditionCountsOnceAndReplayDoesNotMutateInputs()
        {
            var manifest = new[] { "z", "A", "B" };
            var scans = new[] { Label("A", edition: "old"), Label("A"), Label("A") };
            var first = Read(manifest, scans);
            var second = Read(manifest, scans);
            CollectionAssert.AreEqual(new[] { Foreign, Accepted, Repeated }, first.Events.Select(e => e.Status));
            CollectionAssert.AreEqual(new[] { "B", "z" }, first.Missing);
            CollectionAssert.AreEqual(first.Events, second.Events);
            CollectionAssert.AreEqual(first.Missing, second.Missing);
            CollectionAssert.AreEqual(new[] { "z", "A", "B" }, manifest);
            CollectionAssert.AreEqual(new[] { Label("A", edition: "old"), Label("A"), Label("A") }, scans);
        }

        [Test]
        public void NoScansLeavesAllCartonsMissing()
        {
            var receipt = Read(new[] { "a", "Z", "A" });
            Assert.IsEmpty(receipt.Events);
            CollectionAssert.AreEqual(new[] { "A", "Z", "a" }, receipt.Missing);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)128, CargoFit.Verdict.Unknown)]
        [TestCase(None, CargoFit.Verdict.Incompatible)]
        [TestCase(LooseBulk, CargoFit.Verdict.Incompatible)]
        public void BlockedCourseHasNoReceipt(CargoFit.Feature? declared, CargoFit.Verdict verdict)
        {
            var result = Check(declared, "P", "T", "E", new[] { "A" }, new[] { Label("A") });
            Assert.AreEqual(verdict, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void InvalidManifestAndScansAreDataErrors()
        {
            var ids = new[] { "A" };
            Assert.Throws<ArgumentNullException>(() => Read(null));
            Assert.Throws<ArgumentNullException>(() => Read(ids, null));
            Assert.Throws<ArgumentException>(() => Read(Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => Read(new[] { "A", "A" }));
            Assert.Throws<ArgumentException>(() => Read(new[] { " " }));
            Assert.Throws<ArgumentException>(() => Read(ids, default(Scan)));
            Assert.Throws<ArgumentException>(() => Read(ids, Label(null)));
            Assert.Throws<ArgumentException>(() => Read(ids, Label("A", title: "")));
            Assert.Throws<ArgumentException>(() => Read(ids, Label("A", edition: " E")));
            Assert.Throws<ArgumentException>(() => Check(Pallets, null, "T", "E", ids, Array.Empty<Scan>()));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", "", "E", ids, Array.Empty<Scan>()));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", "T", " ", ids, Array.Empty<Scan>()));
        }
    }
}
