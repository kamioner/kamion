#nullable enable
using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryBundles
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // Target and tolerance count seedlings. Each ID identifies one stock entry.
        public static (Outcome Status, string? Id, long Bundles, long Surplus) Select(
            CargoFit.Feature? declared, long target, long tolerance,
            IReadOnlyList<(string Id, long Size, long Available)>? stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, 0, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, 0, 0);

            if (target <= 0 || tolerance < 0 || stock == null)
                return (Outcome.InvalidInput, null, 0, 0);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            (Outcome Status, string? Id, long Bundles, long Surplus) best =
                (Outcome.NoSolution, null, 0, 0);
            foreach (var (id, size, available) in stock)
            {
                if (string.IsNullOrWhiteSpace(id) || !ids.Add(id) || size <= 0 || available < 0)
                    return (Outcome.InvalidInput, null, 0, 0);

                // Avoid forming target + tolerance or bundles * size, which may exceed Int64.
                long remainder = target % size;
                long bundles = checked(target / size + (remainder == 0 ? 0 : 1));
                long surplus = remainder == 0 ? 0 : size - remainder;
                if (bundles > available || surplus > tolerance)
                    continue;

                if (best.Status != Outcome.Success || bundles < best.Bundles ||
                    (bundles == best.Bundles && string.CompareOrdinal(id, best.Id) < 0))
                    best = (Outcome.Success, id, bundles, surplus);
            }
            return best;
        }
    }
}
