using System;
using System.Linq;
using Game.Gameplay;

using H = Game.Gameplay.BilliardClubHandover;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic table and crate labels.
    public class B6012Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Empty = Array.Empty<string>();
        private static readonly string[] One = { "A" };


        public void PartialDeliveryKeepsManifestOrder()
        {
            var result = H.Evaluate(Pallets | CargoFit.Feature.Refrigeration, new[]
            {
                new H.Table("Z", new[] { "z", "B", "a", "A" }, new[] { "A", "B" }, new[] { "A", "B" }),
                new H.Table("a", One, One, Empty),
                new H.Table("A", One, Empty, Empty)
            });
            Check.IsTrue(result.Status == CargoFit.Verdict.Compatible);
            var rows = result.Receipts;
            Check.IsTrue(rows.Select(r => r.TableId).SequenceEqual(new[] { "Z", "a", "A" }));
            Check.IsTrue(rows[0].Missing.SequenceEqual(new[] { "z", "a" }));
            Check.IsTrue(rows[0].Claims.SequenceEqual(new[] { "B", "A" }));
            Check.IsTrue(!rows[0].Released);
            Check.IsTrue(rows[1].Released);
            Check.IsTrue(!rows[2].Released && rows[2].Missing.SequenceEqual(One));
            Check.IsTrue(rows[2].Claims.Count == 0);
        }


        public void LastCrateMustBeIntact()
        {
            var required = new[] { "A", "B" };
            var scans = new[] { "B", "A", "B" };
            var damaged = new[] { "B", "B" };
            var table = new H.Table("T", required, scans, damaged);
            var first = H.Evaluate(Pallets, new[] { table }).Receipts.Single();
            var again = H.Evaluate(Pallets, new[] { table }).Receipts.Single();
            Check.IsTrue(!first.Released && first.Missing.Count == 0);
            Check.IsTrue(first.Claims.SequenceEqual(new[] { "B" }));
            Check.IsTrue(!again.Released && again.Claims.SequenceEqual(first.Claims));
            Check.IsTrue(scans.SequenceEqual(new[] { "B", "A", "B" }));
            Check.IsTrue(damaged.SequenceEqual(new[] { "B", "B" }));
            Check.IsTrue(required.SequenceEqual(new[] { "A", "B" }));
            var clean = new H.Table("T", required, scans, Empty);
            Check.IsTrue(H.Evaluate(Pallets, new[] { clean }).Receipts.Single().Released);
        }


        public void RepeatedScanCannotReplaceMissingCrate()
        {
            var table = new H.Table("T", new[] { "A", "a" }, new[] { "A", "A" }, Empty);
            var row = H.Evaluate(Pallets, new[] { table }).Receipts.Single();
            Check.IsTrue(!row.Released);
            Check.IsTrue(row.Missing.SequenceEqual(new[] { "a" }));
            Check.IsTrue(row.Claims.Count == 0);
        }


        public void BlockedTripsSkipEvenManifestValidation()
        {
            var unknown = H.Evaluate(null, null);
            var invalid = H.Evaluate((CargoFit.Feature)int.MaxValue, null);
            var blocked = H.Evaluate(CargoFit.Feature.None, null);
            Check.IsTrue(unknown.Status == CargoFit.Verdict.Unknown && unknown.Receipts.Count == 0);
            Check.IsTrue(invalid.Status == CargoFit.Verdict.Unknown && invalid.Receipts.Count == 0);
            Check.IsTrue(blocked.Status == CargoFit.Verdict.Incompatible && blocked.Receipts.Count == 0);
        }


        public void RejectsMalformedManifests()
        {
            var valid = new H.Table("T", One, One, Empty);
            Check.Throws<ArgumentException>(() => H.Evaluate(Pallets, null));
            Check.Throws<ArgumentException>(() => H.Evaluate(Pallets, Array.Empty<H.Table>()));
            Check.Throws<ArgumentException>(() => H.Evaluate(Pallets, new H.Table[] { null }));
            Check.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { valid, valid }));
            Check.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table(" ", One, One, Empty) }));
            Check.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", Empty, Empty, Empty) }));
            Check.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", One, null, Empty) }));
            Check.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", One, One, null) }));
            Check.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", new[] { "A", "A" }, One, Empty) }));
            Check.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", new[] { " A" }, Empty, Empty) }));
            Check.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", One, new[] { "B" }, Empty) }));
            Check.Throws<ArgumentException>(() => H.Evaluate(Pallets, new[] { new H.Table("T", One, Empty, One) }));
        }
    }
}
