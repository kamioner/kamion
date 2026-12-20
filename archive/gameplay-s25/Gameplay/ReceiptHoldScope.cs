using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class ReceiptHoldScope
    {
        public enum Target { Carton, Pallet, Lot }

        public readonly struct Hold
        {
            public readonly Target Kind;
            public readonly string Id;
            public readonly string Reason;

            public Hold(Target kind, string id, string reason)
            {
                Kind = kind;
                Id = id;
                Reason = reason;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Status { get; }
            public IReadOnlyDictionary<string, IReadOnlyList<string>> Held { get; }
            public IReadOnlyList<Hold> Unresolved { get; }

            internal Result(CargoFit.Verdict status,
                SortedDictionary<string, IReadOnlyList<string>> held, List<Hold> unresolved)
            {
                Status = status;
                Held = new System.Collections.ObjectModel.ReadOnlyDictionary<string, IReadOnlyList<string>>(held);
                Unresolved = unresolved.AsReadOnly();
            }
        }

        // One delivery. Each manifest row represents exactly one carton.
        public static Result Resolve(CargoFit.Feature? declared,
            IReadOnlyList<(string Carton, string Pallet, string Lot)> manifest,
            IReadOnlyList<Hold> holds)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var ordinal = StringComparer.Ordinal;
            var held = new SortedDictionary<string, IReadOnlyList<string>>(ordinal);
            var unresolved = new List<Hold>();
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status, held, unresolved);

            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (holds == null) throw new ArgumentNullException(nameof(holds));

            var cartons = new HashSet<string>(ordinal);
            var pallets = new HashSet<string>(ordinal);
            var lots = new HashSet<string>(ordinal);
            foreach (var row in manifest)
            {
                if (string.IsNullOrWhiteSpace(row.Carton) || string.IsNullOrWhiteSpace(row.Pallet) ||
                    string.IsNullOrWhiteSpace(row.Lot) || !cartons.Add(row.Carton))
                    throw new ArgumentException("Missing ID or duplicate carton.", nameof(manifest));
                pallets.Add(row.Pallet);
                lots.Add(row.Lot);
            }

            var byCarton = new Dictionary<string, SortedSet<string>>(ordinal);
            var byPallet = new Dictionary<string, SortedSet<string>>(ordinal);
            var byLot = new Dictionary<string, SortedSet<string>>(ordinal);
            foreach (var hold in holds)
            {
                if (string.IsNullOrWhiteSpace(hold.Id) || string.IsNullOrWhiteSpace(hold.Reason))
                    throw new ArgumentException("Missing target ID or reason.", nameof(holds));

                var (ids, index) = hold.Kind switch
                {
                    Target.Carton => (cartons, byCarton),
                    Target.Pallet => (pallets, byPallet),
                    Target.Lot => (lots, byLot),
                    _ => throw new ArgumentOutOfRangeException(nameof(holds))
                };
                if (!ids.Contains(hold.Id))
                {
                    unresolved.Add(hold);
                    continue;
                }
                if (!index.TryGetValue(hold.Id, out var reasons))
                    index.Add(hold.Id, reasons = new SortedSet<string>(ordinal));
                reasons.Add(hold.Reason);
            }

            foreach (var row in manifest)
            {
                var reasons = new SortedSet<string>(ordinal);
                if (byCarton.TryGetValue(row.Carton, out var direct)) reasons.UnionWith(direct);
                if (byPallet.TryGetValue(row.Pallet, out var pallet)) reasons.UnionWith(pallet);
                if (byLot.TryGetValue(row.Lot, out var lot)) reasons.UnionWith(lot);
                if (reasons.Count > 0) held.Add(row.Carton, Array.AsReadOnly(reasons.ToArray()));
            }

            unresolved.Sort((a, b) =>
            {
                int order = a.Kind.CompareTo(b.Kind);
                if (order == 0) order = ordinal.Compare(a.Id, b.Id);
                return order != 0 ? order : ordinal.Compare(a.Reason, b.Reason);
            });
            return new Result(status, held, unresolved);
        }
    }
}
