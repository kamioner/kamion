using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferRepack
    {
        public readonly struct Carrier
        {
            public readonly string Destination, Kind;
            public readonly long Cartons;
            public readonly bool Damaged;

            public Carrier(string destination, string kind, long cartons, bool damaged)
            {
                Destination = destination;
                Kind = kind;
                Cartons = cartons;
                Damaged = damaged;
            }
        }

        public readonly struct Row
        {
            public readonly string Destination, Kind;
            public readonly long FullPallets, LastPartialCartons;
            public long NewPallets => FullPallets + (LastPartialCartons == 0 ? 0 : 1);

            internal Row(string destination, string kind, long cartons, long capacity)
            {
                Destination = destination;
                Kind = kind;
                FullPallets = cartons / capacity;
                LastPartialCartons = cartons % capacity;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Status;
            public readonly IReadOnlyList<Row> Rows;
            public readonly long? NewPallets;

            internal Result(CargoFit.Verdict status, IReadOnlyList<Row> rows, long? newPallets)
            {
                Status = status;
                Rows = rows;
                NewPallets = newPallets;
            }
        }

        public static Result Evaluate(CargoFit.Feature? declared, IEnumerable<Carrier> carriers,
            IReadOnlyDictionary<string, long> capacities)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status, Array.Empty<Row>(), null);

            if (carriers == null) throw new ArgumentNullException(nameof(carriers));
            if (capacities == null) throw new ArgumentNullException(nameof(capacities));

            // The caller's dictionary may use case-insensitive lookup.
            var limits = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var entry in capacities)
            {
                if (string.IsNullOrWhiteSpace(entry.Key) || entry.Value <= 0)
                    throw new ArgumentException("Expected a kind and positive capacity.", nameof(capacities));
                limits.Add(entry.Key, entry.Value);
            }

            var totals = new SortedDictionary<string, SortedDictionary<string, long>>(StringComparer.Ordinal);
            foreach (var carrier in carriers)
            {
                if (!carrier.Damaged) continue;
                if (string.IsNullOrWhiteSpace(carrier.Destination) || string.IsNullOrWhiteSpace(carrier.Kind))
                    throw new ArgumentException("Missing destination or kind.", nameof(carriers));
                if (carrier.Cartons < 0) throw new ArgumentOutOfRangeException(nameof(carriers));
                if (carrier.Cartons == 0) continue;
                if (!limits.ContainsKey(carrier.Kind))
                    throw new ArgumentException("Missing capacity for " + carrier.Kind, nameof(capacities));

                if (!totals.TryGetValue(carrier.Destination, out var kinds))
                {
                    kinds = new SortedDictionary<string, long>(StringComparer.Ordinal);
                    totals.Add(carrier.Destination, kinds);
                }
                kinds.TryGetValue(carrier.Kind, out long previous);
                kinds[carrier.Kind] = checked(previous + carrier.Cartons);
            }

            var rows = new List<Row>();
            long count = 0;
            foreach (var destination in totals)
            foreach (var kind in destination.Value)
            {
                var row = new Row(destination.Key, kind.Key, kind.Value, limits[kind.Key]);
                count = checked(count + row.NewPallets);
                rows.Add(row);
            }
            return new Result(status, rows.AsReadOnly(), count);
        }
    }
}
