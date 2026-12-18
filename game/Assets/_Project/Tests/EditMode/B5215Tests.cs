using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ChessReturns;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all identifiers and scans are synthetic.
    public sealed class B5215Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private readonly Manifest[] clubs = { new Manifest("A", "a", "Z"), new Manifest("B", "b") };
        private readonly Crate[] crates = { new Crate("1", "A"), new Crate("2", "B"), new Crate("3", "A") };

        [Test]
        public void CompleteReturnPreservesOrderAndInputs()
        {
            var scans = new[] { new Scan("2", "b"), new Scan("1", "a"), new Scan("3", "Z"), new Scan("2", "b") };
            var original = (Scan[])scans.Clone();
            for (int i = 0; i < 2; i++)
            {
                var outcome = Reconcile(Pallets | CargoFit.Feature.Refrigeration, clubs, crates, scans);
                Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Status);
                Assert.AreEqual(new[] { original[0], original[1], original[2] }, outcome.Result.Returned);
                Assert.IsEmpty(outcome.Result.Foreign);
                Assert.IsEmpty(outcome.Result.Missing);
                Assert.IsEmpty(outcome.Result.Multiple);
                Assert.AreEqual(original, scans);
                Assert.AreEqual(new[] { "a", "Z" }, clubs[0].SetIds);
                Assert.AreEqual(new[] { new Crate("1", "A"), new Crate("2", "B"), new Crate("3", "A") }, crates);
            }
        }

        [Test]
        public void MutualSwapIsForeignInBothCrates()
        {
            var scans = new[] { new Scan("2", "a"), new Scan("1", "b") };
            var report = Reconcile(Pallets, clubs, crates, scans).Result;
            Assert.AreEqual(scans, report.Foreign);
            Assert.AreEqual(new[] { "Z" }, report.Missing);
            Assert.IsEmpty(report.Returned);
            Assert.IsEmpty(report.Multiple);
        }

        [Test]
        public void MultipleUsesCrateIdentityAndFirstObservation()
        {
            var report = Reconcile(Pallets, clubs, crates, new[] {
                new Scan("1", "a"), new Scan("2", "Z"), new Scan("1", "Z"),
                new Scan("3", "a"), new Scan("2", "Z"), new Scan("3", "Z"),
                new Scan("1", "X"), new Scan("1", "X"), new Scan("2", "X")
            }).Result;
            Assert.AreEqual(new[] { "a", "Z", "X" }, report.Multiple);
            Assert.AreEqual(new[] { new Scan("2", "Z"), new Scan("1", "X"), new Scan("2", "X") }, report.Foreign);
            Assert.IsEmpty(report.Returned);
            Assert.AreEqual(new[] { "b" }, report.Missing);
        }

        [Test]
        public void NoScansLeavesAllMissingOrdinal()
        {
            var report = Reconcile(Pallets, clubs, Array.Empty<Crate>(), Array.Empty<Scan>()).Result;
            Assert.AreEqual(new[] { "Z", "a", "b" }, report.Missing);
            Assert.IsEmpty(report.Returned);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)128 })
            {
                var unknown = Reconcile(feature, null, null, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
                Assert.IsNull(unknown.Result);
            }
            var blocked = Reconcile(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var empty = Array.Empty<Scan>();
            Assert.Throws<ArgumentNullException>(() => Reconcile(Pallets, null, crates, empty));
            Assert.Throws<ArgumentNullException>(() => Reconcile(Pallets, clubs, null, empty));
            Assert.Throws<ArgumentNullException>(() => Reconcile(Pallets, clubs, crates, null));
            void Invalid(params Manifest[] manifests) =>
                Assert.Throws<ArgumentException>(() => Reconcile(Pallets, manifests, Array.Empty<Crate>(), empty));
            Invalid(new Manifest(" ", "a"));
            Invalid(new Manifest("A", null));
            Invalid(new Manifest("A", ""));
            Invalid(new Manifest("A", "a", "a"));
            Invalid(clubs[0], new Manifest("B", "a"));
            Invalid(clubs[0], new Manifest("A", "b"));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets, clubs, new[] { crates[0], crates[0] }, empty));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets, clubs, new[] { new Crate("", "A") }, empty));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets, clubs, new[] { new Crate("1", "C") }, empty));
        }

        [Test]
        public void RejectsMalformedScans()
        {
            foreach (var scan in new[] { new Scan(null, "a"), new Scan("1", " "), new Scan("4", "a") })
                Assert.Throws<ArgumentException>(() => Reconcile(Pallets, clubs, crates, new[] { scan }));
        }
    }
}
