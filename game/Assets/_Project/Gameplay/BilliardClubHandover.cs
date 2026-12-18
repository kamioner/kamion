using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BilliardClubHandover
    {
        // One snapshot per table. Crate labels are local to the table.
        public sealed class Table
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> Required, Delivered, Damaged;

            public Table(string id, IReadOnlyList<string> required,
                IReadOnlyList<string> delivered, IReadOnlyList<string> damaged)
            {
                Id = id;
                Required = required;
                Delivered = delivered;
                Damaged = damaged;
            }
        }

        public sealed class Receipt
        {
            public readonly string TableId;
            public readonly IReadOnlyList<string> Missing, Claims;
            public bool Released => Missing.Count == 0 && Claims.Count == 0;

            internal Receipt(string id, List<string> missing, List<string> claims)
            {
                TableId = id;
                Missing = missing.AsReadOnly();
                Claims = claims.AsReadOnly();
            }
        }

        // Invalid manifests throw ArgumentException. A blocked trip produces no receipts.
        public static (CargoFit.Verdict Status, IReadOnlyList<Receipt> Receipts) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Table> tables)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Array.Empty<Receipt>());

            if (tables == null || tables.Count <= 0)
                throw new ArgumentException("Expected a non-empty manifest.", nameof(tables));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var receipts = new List<Receipt>();
            foreach (var table in tables)
            {
                if (table == null || !ValidId(table.Id) || !ids.Add(table.Id))
                    throw new ArgumentException("Invalid or duplicate table ID.", nameof(tables));

                var required = Index(table.Required, true);
                var delivered = Index(table.Delivered, false);
                var damaged = Index(table.Damaged, false);
                if (!delivered.IsSubsetOf(required) || !damaged.IsSubsetOf(delivered))
                    throw new ArgumentException("Expected damaged ⊆ delivered ⊆ required.", nameof(tables));

                var missing = new List<string>();
                var claims = new List<string>();
                foreach (string crate in table.Required)
                {
                    if (!delivered.Contains(crate)) missing.Add(crate);
                    else if (damaged.Contains(crate)) claims.Add(crate);
                }
                receipts.Add(new Receipt(table.Id, missing, claims));
            }
            return (fit.Status, receipts.AsReadOnly());
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        private static HashSet<string> Index(IReadOnlyList<string> crates, bool manifest)
        {
            if (crates == null || crates.Count < 0 || (manifest && crates.Count == 0))
                throw new ArgumentException("Invalid crate list.", nameof(crates));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in crates)
            {
                if (!ValidId(id) || (!ids.Add(id) && manifest))
                    throw new ArgumentException("Invalid crate ID or duplicate requirement.", nameof(crates));
            }
            return ids;
        }
    }
}
