using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using H = Game.Gameplay.BilliardClubHandover;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic table and crate labels.
    public class B6012Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Empty = Array.Empty<string>();
        private static readonly string[] One = { "A" };

        [Test]
        public void PartialDeliveryKeepsManifestOrder()
        {
            var result = H.Evaluate(Pallets | CargoFit.Feature.Refrigeration, new[]
            {
                new H.Table("Z", new[] { "z", "B", "a", "A" }, new[] { "A", "B" }, new[] { "A", "B" }),
                new H.Table("a", One, One, Empty),
                new H.Table("A", One, Empty, Empty)
            });
            Assert.IsTrue(result.Status == CargoFit.Verdict.Compatible);
            var rows = result.Receipts;
            Assert.IsTrue(rows.Select(r => r.TableId).SequenceEqual(new[] { "Z", "a", "A" }));
            Assert.IsTrue(rows[0].Missing.SequenceEqual(new[] { "z", "a" }));
            Assert.IsTrue(rows[0].Claims.SequenceEqual(new[] { "B", "A" }));
            Assert.IsTrue(!rows[0].Released);
            Assert.IsTrue(rows[1].Released);
            Assert.IsTrue(!rows[2].Released && rows[2].Missing.SequenceEqual(One));
            Assert.IsTrue(rows[2].Claims.Count == 0);
        }

        [Test]
        public void LastCrateMustBeIntact()
        {
            var required = new[] { "A", "B" };
            var scans = new[] { "B", "A", "B" };
            var damaged = new[] { "B", "B" };
            var table = new H.Table("T", required, scans, damaged);
            var first = H.Evaluate(Pallets, new[] { table }).Receipts.Single();
            var again = H.Evaluate(Pallets, new[] { table }).Receipts.Single();
            Assert.IsTrue(!first.Released && first.Missing.Count == 0);
            Assert.IsTrue(first.Claims.SequenceEqual(new[] { "B" }));
            Assert.IsTrue(!again.Released && again.Claims.SequenceEqual(first.Claims));
            Assert.IsTrue(scans.SequenceEqual(new[] { "B", "A", "B" }));
            Assert.IsTrue(damaged.SequenceEqual(new[] { "B", "B" }));
            Assert.IsTrue(required.SequenceEqual(new[] { "A", "B" }));
            var clean = new H.Table("T", required, scans, Empty);
            Assert.IsTrue(H.Evaluate(Pallets, new[] { clean }).Receipts.Single().Released);
        }

        [Test]
        public void RepeatedScanCannotReplaceMissingCrate()
        {
            var table = new H.Table("T", new[] { "A", "a" }, new[] { "A", "A" }, Empty);
            var row = H.Evaluate(Pallets, new[] { table }).Receipts.Single();
            Assert.IsTrue(!row.Released);
            Assert.IsTrue(row.Missing.SequenceEqual(new[] { "a" }));
            Assert.IsTrue(row.Claims.Count == 0);
        }

        [Test]
        public void BlockedTripsSkipEvenManifestValidation()
        {
            var unknown = H.Evaluate(null, null);
            var invalid = H.Evaluate((CargoFit.Feature)int.MaxValue, null);
            var blocked = H.Evaluate(CargoFit.Feature.None, null);
            Assert.IsTrue(unknown.Status == CargoFit.Verdict.Unknown && unknown.Receipts.Count == 0);
            Assert.IsTrue(invalid.Status == CargoFit.Verdict.Unknown && invalid.Receipts.Count == 0);
            Assert.IsTrue(blocked.Status == CargoFit.Verdict.Incompatible && blocked.Receipts.Count == 0);
        }

        [Test]
        public void RejectsMalformedManifests()
        {
            var valid = new H.Table("T", One, One, Empty);
            Assert.Throws<ArgumentException>(() => H.Evaluate(Pallets, null));
            Assert.Throws<ArgumentException>(() => H.Evaluate(Pallets, Array.Empty<H.Table>()));
            Assert.Throws<ArgumentException>(() => H.Evaluate(Pallets, new H.Table[] { null }));
            Assert.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { valid, valid }));
            Assert.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table(" ", One, One, Empty) }));
            Assert.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", Empty, Empty, Empty) }));
            Assert.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", One, null, Empty) }));
            Assert.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", One, One, null) }));
            Assert.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", new[] { "A", "A" }, One, Empty) }));
            Assert.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", new[] { " A" }, Empty, Empty) }));
            Assert.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", One, new[] { "B" }, Empty) }));
            Assert.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", One, Empty, One) }));
        }
    }
}
