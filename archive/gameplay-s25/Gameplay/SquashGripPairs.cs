using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SquashGripPairs
    {
        public enum Part { Wrap, Cap }

        public readonly struct Lot
        {
            public readonly string Id;
            public readonly Part Kind;
            public readonly int GripSize;
            public readonly decimal ThicknessMm;
            public readonly int Count;

            public Lot(string id, Part kind, int gripSize, decimal thicknessMm, int count)
            {
                Id = id;
                Kind = kind;
                GripSize = gripSize;
                ThicknessMm = thicknessMm;
                Count = count;
            }
        }

        public sealed class Result
        {
            public long CompletePairs { get; }
            public IReadOnlyList<(string Id, int Count)> Leftovers { get; }

            internal Result(long pairs, (string Id, int Count)[] leftovers)
            {
                CompletePairs = pairs;
                Leftovers = Array.AsReadOnly(leftovers);
            }
        }

        // Invalid inventory throws. Valid inventory with no match retains all lots.
        public static (CargoFit.Verdict Status, Result Value) Match(
            CargoFit.Feature? declared, IReadOnlyList<Lot> lots)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (lots == null) throw new ArgumentNullException(nameof(lots));

            var ordered = new SortedDictionary<string, Lot>(StringComparer.Ordinal);
            var totals = new Dictionary<(int, decimal), (long Wraps, long Caps)>();
            foreach (var lot in lots)
            {
                if (string.IsNullOrWhiteSpace(lot.Id) || lot.Id != lot.Id.Trim() ||
                    ordered.ContainsKey(lot.Id))
                    throw new ArgumentException("Invalid or duplicate lot ID.", nameof(lots));
                if (lot.GripSize <= 0 || lot.ThicknessMm <= 0 || lot.Count < 0 ||
                    (lot.Kind != Part.Wrap && lot.Kind != Part.Cap))
                    throw new ArgumentOutOfRangeException(nameof(lots));

                ordered.Add(lot.Id, lot);
                var key = (lot.GripSize, lot.ThicknessMm);
                totals.TryGetValue(key, out var stock);
                checked
                {
                    if (lot.Kind == Part.Wrap) stock.Wraps += lot.Count;
                    else stock.Caps += lot.Count;
                }
                totals[key] = stock;
            }

            // Each specification is independent. Spend its opposite stock in ID order.
            long pairs = 0;
            var leftovers = new (string Id, int Count)[ordered.Count];
            int index = 0;
            foreach (var lot in ordered.Values)
            {
                var key = (lot.GripSize, lot.ThicknessMm);
                var stock = totals[key];
                bool wrap = lot.Kind == Part.Wrap;
                int used = (int)Math.Min(lot.Count, wrap ? stock.Caps : stock.Wraps);
                if (wrap)
                {
                    stock.Caps -= used;
                    pairs = checked(pairs + used);
                }
                else stock.Wraps -= used;
                totals[key] = stock;
                leftovers[index++] = (lot.Id, lot.Count - used);
            }
            return (status, new Result(pairs, leftovers));
        }
    }
}
