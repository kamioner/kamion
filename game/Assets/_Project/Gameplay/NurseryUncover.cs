using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryUncover
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // Pallet IDs must be unique. A missing stop has no solution, while an
        // accessible delivery succeeds with an empty list of temporary removals.
        public static (Outcome Status, IReadOnlyList<string> RemoveInOrder) Plan(
            CargoFit.Feature? declared, string currentStop,
            IReadOnlyList<(string PalletId, string StopId)> topFirst)
        {
            var empty = Array.Empty<string>();
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, empty);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, empty);

            if (string.IsNullOrWhiteSpace(currentStop) || topFirst == null)
                return (Outcome.InvalidInput, empty);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            int last = -1;
            for (int i = 0; i < topFirst.Count; i++)
            {
                var pallet = topFirst[i];
                if (string.IsNullOrWhiteSpace(pallet.PalletId) ||
                    string.IsNullOrWhiteSpace(pallet.StopId) || !seen.Add(pallet.PalletId))
                    return (Outcome.InvalidInput, empty);

                if (pallet.StopId == currentStop) last = i;
            }

            if (last < 0) return (Outcome.NoSolution, empty);

            var removals = new List<string>();
            for (int i = 0; i < last; i++)
            {
                var pallet = topFirst[i];
                if (pallet.StopId != currentStop) removals.Add(pallet.PalletId);
            }
            return (Outcome.Success, removals.AsReadOnly());
        }
    }
}
