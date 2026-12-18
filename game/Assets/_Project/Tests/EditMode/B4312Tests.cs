using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StageFreightReturns;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic crate, owner and model IDs.
    public class B4312Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        const Condition Good = Condition.Serviceable;
        const Condition Bad = Condition.Damaged;

        [Test]
        public void SharedModelAndRepeatedScansKeepManifestOwners()
        {
            var manifest = new[] { new Crate("b", "O2", "M"), new Crate("a", "O1", "M"),
                new Crate("A", "O2", "M"), new Crate("c", "O1", "M") };
            var scans = new[] { new Scan("x", Bad), new Scan("a", Good), new Scan("b", Bad),
                new Scan("A", Good), new Scan("a", Good), new Scan("Z", Good), new Scan("x", Bad) };
            var originalManifest = manifest.ToArray();
            var originalScans = scans.ToArray();

            var report = Reconcile(Pallets | CargoFit.Feature.Refrigeration, manifest, scans);

            Assert.That(report.Status, Is.EqualTo(Outcome.Reconciled));
            Assert.That(report.Serviceable, Is.EqualTo(new[] { originalManifest[2], originalManifest[1] }));
            Assert.That(report.Damaged, Is.EqualTo(new[] { originalManifest[0] }));
            Assert.That(report.Missing, Is.EqualTo(new[] { originalManifest[3] }));
            Assert.That(report.UnknownIds, Is.EqualTo(new[] { "Z", "x" }));
            Assert.That(manifest, Is.EqualTo(originalManifest));
            Assert.That(scans, Is.EqualTo(originalScans));
        }

        [Test]
        public void NoScansLeavesAllMissing()
        {
            var crate = new Crate("B", "O", "M");
            var report = Reconcile(Pallets, new[] { crate }, new Scan[0]);
            Assert.That(report.Status, Is.EqualTo(Outcome.Reconciled));
            Assert.That(report.Missing, Is.EqualTo(new[] { crate }));
        }

        [TestCase("B")]
        [TestCase("unknown")]
        public void ConflictsRejectWholeBatch(string id)
        {
            var scans = new[] { new Scan(id, Bad), new Scan(id, Good) };
            AssertEmpty(Reconcile(Pallets, new[] { new Crate("B", "O", "M") }, scans), Outcome.InvalidData);
        }

        [TestCase("", "O", "M")]
        [TestCase("B", " ", "M")]
        [TestCase("B", "O", null)]
        [TestCase("B", "O", "M")]
        [TestCase("B", "other", "M")]
        public void InvalidOrDuplicateDefinition(string id, string owner, string model)
        {
            var manifest = new[] { new Crate("B", "O", "M"), new Crate(id, owner, model) };
            Assert.That(Reconcile(Pallets, manifest, new Scan[0]).Status, Is.EqualTo(Outcome.InvalidData));
        }

        [TestCase(" ", Good)]
        [TestCase(null, Bad)]
        [TestCase("x", (Condition)int.MaxValue)]
        [TestCase("x", (Condition)(-1))]
        public void InvalidScan(string id, Condition state)
        {
            var report = Reconcile(Pallets, new Crate[0], new[] { new Scan(id, state) });
            Assert.That(report.Status, Is.EqualTo(Outcome.InvalidData));
        }

        [Test]
        public void FitPrecedesValidation()
        {
            AssertEmpty(Reconcile(null, null, null), Outcome.Unknown);
            AssertEmpty(Reconcile((CargoFit.Feature)(-1), null, null), Outcome.Unknown);
            AssertEmpty(Reconcile(CargoFit.Feature.None, null, null), Outcome.Incompatible);
            AssertEmpty(Reconcile(Pallets, null, new Scan[0]), Outcome.InvalidData);
            AssertEmpty(Reconcile(Pallets, new Crate[0], null), Outcome.InvalidData);
        }

        static void AssertEmpty(Report report, Outcome expected)
        {
            Assert.That(report.Status, Is.EqualTo(expected));
            Assert.That(report.Serviceable, Is.Empty);
            Assert.That(report.Damaged, Is.Empty);
            Assert.That(report.Missing, Is.Empty);
            Assert.That(report.UnknownIds, Is.Empty);
        }
    }
}
