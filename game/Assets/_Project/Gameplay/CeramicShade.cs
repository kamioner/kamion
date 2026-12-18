using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CeramicShade
    {
        public enum Outcome { NotChecked, InvalidData, Selected, Shortage }

        // Snapshot of free cartons, with reservations already deducted.
        public readonly struct Lot
        {
            public readonly string Id, ProductId, Shade, Caliber;
            public readonly long FreeCartons;

            public Lot(string id, string productId, string shade, string caliber, long freeCartons)
            {
                Id = id;
                ProductId = productId;
                Shade = shade;
                Caliber = caliber;
                FreeCartons = freeCartons;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            // On shortage this identifies the largest single pair, if available.
            public readonly string Shade, Caliber;
            public readonly long PairCartons, TotalCartons, MissingCartons;
            public bool OnlyMixWouldFit => Status == Outcome.Shortage &&
                TotalCartons - PairCartons >= MissingCartons;

            internal Result(CargoFit.Verdict fit, Outcome status,
                string shade = null, string caliber = null, long pair = 0,
                long total = 0, long missing = 0)
            {
                Fit = fit;
                Status = status;
                Shade = shade;
                Caliber = caliber;
                PairCartons = pair;
                TotalCartons = total;
                MissingCartons = missing;
            }
        }

        public static Result Select(CargoFit.Feature? declared, string productId,
            long requiredCartons, IReadOnlyList<Lot> lots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotChecked);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (string.IsNullOrWhiteSpace(productId) || requiredCartons <= 0 || lots == null)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var pairs = new Dictionary<(string Shade, string Caliber), long>();
            long total = 0;
            foreach (var lot in lots)
            {
                if (string.IsNullOrWhiteSpace(lot.Id) || !ids.Add(lot.Id) ||
                    string.IsNullOrWhiteSpace(lot.ProductId) || string.IsNullOrWhiteSpace(lot.Shade) ||
                    string.IsNullOrWhiteSpace(lot.Caliber) || lot.FreeCartons < 0)
                    return invalid;
                if (lot.ProductId != productId || lot.FreeCartons == 0) continue;

                // Nonnegative pair sums cannot exceed the product total.
                if (lot.FreeCartons > long.MaxValue - total) return invalid;
                total += lot.FreeCartons;
                var key = (lot.Shade, lot.Caliber);
                pairs.TryGetValue(key, out long count);
                pairs[key] = count + lot.FreeCartons;
            }

            (string Shade, string Caliber) best = default;
            long available = 0;
            foreach (var pair in pairs)
            {
                if (pair.Value == available)
                {
                    int order = string.CompareOrdinal(pair.Key.Shade, best.Shade);
                    if (order > 0 || (order == 0 &&
                        string.CompareOrdinal(pair.Key.Caliber, best.Caliber) >= 0)) continue;
                }
                else if (available >= requiredCartons)
                {
                    if (pair.Value < requiredCartons || pair.Value > available) continue;
                }
                else if (pair.Value < available) continue;

                best = pair.Key;
                available = pair.Value;
            }

            long missing = Math.Max(0L, requiredCartons - available);
            return new Result(fit, missing == 0 ? Outcome.Selected : Outcome.Shortage,
                best.Shade, best.Caliber, available, total, missing);
        }
    }
}
